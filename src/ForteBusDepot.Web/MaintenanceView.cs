using System;
using System.Globalization;
using System.Web;

namespace ForteBusDepot.Web
{
    /// <summary>
    /// Presentation helpers shared by the five Maintenance Staff pages.
    ///
    /// WHY A SHARED CLASS
    /// ------------------
    /// Dashboard, Bus Maintenance, Bus Condition, Repair Logs and Service Schedule
    /// all render the same three things: a status, a cost and a date. Before this
    /// they each printed the raw column - "Completed", "1250.0000", "2026-03-12
    /// 00:00:00" - and any change to how a status looks had to be made five times.
    /// The rules live here once, so the five screens cannot drift apart.
    ///
    /// These are called from data-binding expressions in the .aspx files, e.g.
    ///     &lt;%# MaintenanceView.StatusPill(Eval("Status")) %&gt;
    /// so they return finished HTML. Every value that came from the database is
    /// passed through HttpUtility.HtmlEncode before it is placed in that HTML -
    /// a maintenance note typed by a technician must never be able to inject
    /// markup into the page.
    /// </summary>
    public static class MaintenanceView
    {
        // ------------------------------------------------------------------
        // STATUS
        // ------------------------------------------------------------------

        /// <summary>
        /// Renders a maintenance/report status as a coloured pill.
        /// Green = finished, amber = under way, red = not started or a breakdown.
        /// </summary>
        public static string StatusPill(object status)
        {
            string text = Convert.ToString(status);
            if (string.IsNullOrWhiteSpace(text)) return Pill("Unknown", "pill-muted");

            switch (text.Trim().ToLowerInvariant())
            {
                case "completed":
                case "closed":
                case "resolved":
                    return Pill(text, "pill-ok");

                case "in progress":
                case "inprogress":
                case "scheduled":
                    return Pill(text, "pill-warn");

                case "pending":
                case "open":
                case "breakdown":
                    return Pill(text, "pill-crit");

                default:
                    return Pill(text, "pill-muted");
            }
        }

        /// <summary>
        /// Renders an inspection condition as a pill. Anything worse than Fair is
        /// red, because an unroadworthy bus is the one thing on this screen that
        /// has to be impossible to skim past.
        /// </summary>
        public static string ConditionPill(object condition)
        {
            string text = Convert.ToString(condition);
            if (string.IsNullOrWhiteSpace(text)) return Pill("Not recorded", "pill-muted");

            switch (text.Trim().ToLowerInvariant())
            {
                case "good":            return Pill(text, "pill-ok");
                case "fair":            return Pill(text, "pill-warn");
                case "poor":
                case "unroadworthy":
                case "out of service":  return Pill(text, "pill-crit");
                default:                return Pill(text, "pill-muted");
            }
        }

        // ------------------------------------------------------------------
        // DATES
        // ------------------------------------------------------------------

        /// <summary>A date column, or an em dash when the column is NULL.</summary>
        public static string DateCell(object value)
        {
            if (value == null || value == DBNull.Value) return "<span class=\"muted-cell\">&mdash;</span>";
            return HttpUtility.HtmlEncode(Convert.ToDateTime(value).ToString("dd MMM yyyy", CultureInfo.CurrentCulture));
        }

        /// <summary>A date and time column, or an em dash when the column is NULL.</summary>
        public static string DateTimeCell(object value)
        {
            if (value == null || value == DBNull.Value) return "<span class=\"muted-cell\">&mdash;</span>";
            return HttpUtility.HtmlEncode(Convert.ToDateTime(value).ToString("dd MMM yyyy, HH:mm", CultureInfo.CurrentCulture));
        }

        /// <summary>
        /// Turns a next-service date into the sentence the workshop actually needs:
        /// how many days late it is, or how long is left. Change Specification v1.0
        /// Part 5 asks for an overdue list with a days-overdue column; this is the
        /// column, computed at render time from data the page already reads, so it
        /// needs no schema change and no second query.
        /// </summary>
        public static string DueLabel(object nextServiceDate, object status)
        {
            return DueLabel(nextServiceDate, status, null);
        }

        /// <summary>
        /// The same label, aware of whether this row holds the bus's CURRENT service
        /// date (see CurrentServiceSql). A completed routine service still carries the
        /// date the NEXT service is due, so on the current row the date decides the
        /// label whatever the job's status. An older row, superseded by a later job,
        /// keeps the plain status-based label.
        /// </summary>
        public static string DueLabel(object nextServiceDate, object status, object isCurrent)
        {
            bool current = isCurrent != null && isCurrent != DBNull.Value
                           && Convert.ToInt32(isCurrent, CultureInfo.InvariantCulture) == 1;
            if (current) status = null;

            string state = Convert.ToString(status);
            if (!string.IsNullOrEmpty(state) &&
                state.Trim().Equals("Completed", StringComparison.OrdinalIgnoreCase))
                return Pill("Done", "pill-ok");

            if (nextServiceDate == null || nextServiceDate == DBNull.Value)
                return Pill("Not scheduled", "pill-muted");

            DateTime due = Convert.ToDateTime(nextServiceDate).Date;
            int days = (due - DateTime.Today).Days;

            if (days < 0)  return Pill("Overdue " + Plural(-days, "day"), "pill-crit");
            if (days == 0) return Pill("Due today", "pill-crit");
            if (days <= 7) return Pill("In " + Plural(days, "day"), "pill-warn");

            return Pill("In " + Plural(days, "day"), "pill-muted");
        }

        // ------------------------------------------------------------------
        // WHEN IS EACH BUS NEXT DUE
        // ------------------------------------------------------------------

        /// <summary>
        /// One row per bus: the bus's CURRENT next-service date (November 2026).
        ///
        /// It is the NextServiceDate of the bus's latest job that set one (latest by
        /// MaintenanceDate, then MaintenanceID), whatever that job's status. The old
        /// rule, "NextServiceDate has passed AND Status is not Completed", missed the
        /// normal case: a routine service is saved as Completed with its next service
        /// 90 days ahead, so when that day passed the bus was never counted as overdue.
        /// Taking only the latest job per bus also stops an older date, already dealt
        /// with by a later service, from being counted again.
        ///
        /// Inspections carry no service date and retired buses need no service, so
        /// both are left out. Columns: BusID, MaintenanceID, NextServiceDate. Use it as
        /// a derived table: "FROM (" + CurrentServiceSql + ") cur". Every overdue and
        /// due-soon count in the solution reads this one definition.
        /// </summary>
        public const string CurrentServiceSql = @"
            SELECT svc.BusID, svc.MaintenanceID, svc.NextServiceDate
            FROM  (SELECT m.BusID, m.MaintenanceID, m.NextServiceDate,
                          ROW_NUMBER() OVER (PARTITION BY m.BusID
                                             ORDER BY m.MaintenanceDate DESC, m.MaintenanceID DESC) AS RowNo
                   FROM   Maintenance m
                          INNER JOIN Buses b ON b.BusID = m.BusID
                   WHERE  m.NextServiceDate IS NOT NULL
                     AND  ISNULL(m.MaintenanceType, '') <> 'Inspection'
                     AND  ISNULL(b.Status, 'Active') <> 'Retired') svc
            WHERE  svc.RowNo = 1";

        /// <summary>Number of buses whose current next-service date has passed.</summary>
        public const string OverdueCountSql =
            "SELECT COUNT(*) FROM (" + CurrentServiceSql + ") cur " +
            "WHERE cur.NextServiceDate < CAST(GETDATE() AS DATE)";

        // ------------------------------------------------------------------
        // MONEY
        // ------------------------------------------------------------------

        /// <summary>
        /// Cost as rands. The column is DECIMAL, so binding it directly printed
        /// "1250.0000" on every repair row.
        /// </summary>
        public static string Money(object value)
        {
            if (value == null || value == DBNull.Value) return "<span class=\"muted-cell\">&mdash;</span>";

            decimal amount;
            if (!decimal.TryParse(Convert.ToString(value), NumberStyles.Any,
                                  CultureInfo.CurrentCulture, out amount))
                return HttpUtility.HtmlEncode(Convert.ToString(value));

            return "R&nbsp;" + HttpUtility.HtmlEncode(amount.ToString("N2", CultureInfo.CurrentCulture));
        }

        // ------------------------------------------------------------------
        // TEXT
        // ------------------------------------------------------------------

        /// <summary>
        /// Long free-text notes, trimmed for a table cell with the full text kept
        /// in the tooltip. A three-paragraph breakdown description otherwise makes
        /// one row as tall as the rest of the grid put together.
        /// </summary>
        public static string Excerpt(object value, int maxLength)
        {
            string text = Convert.ToString(value);
            if (string.IsNullOrWhiteSpace(text)) return "<span class=\"muted-cell\">&mdash;</span>";

            text = text.Trim();
            if (text.Length <= maxLength) return HttpUtility.HtmlEncode(text);

            return "<span title=\"" + HttpUtility.HtmlAttributeEncode(text) + "\">"
                 + HttpUtility.HtmlEncode(text.Substring(0, maxLength).TrimEnd()) + "&hellip;</span>";
        }

        // ------------------------------------------------------------------

        private static string Pill(string text, string modifier)
        {
            return "<span class=\"pill " + modifier + "\">" + HttpUtility.HtmlEncode(text) + "</span>";
        }

        private static string Plural(int count, string noun)
        {
            return count + " " + noun + (count == 1 ? string.Empty : "s");
        }
    }
}
