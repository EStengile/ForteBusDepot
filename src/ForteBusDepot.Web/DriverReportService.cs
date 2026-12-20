using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web;

namespace ForteBusDepot.Web
{
    /// <summary>
    /// Everything the system does with dbo.DriverReports, in one place.
    ///
    /// WHY THIS CLASS EXISTS
    /// ---------------------
    /// A driver's issue report is read by four screens with three different masters:
    /// the maintenance queue, the administrator's queue, the driver's own history, and
    /// the counters in two shells. Before this, each of those wrote its own SQL, and
    /// they had already drifted: the maintenance dashboard looked for
    /// ReportType = 'Breakdown' and ignored the other four types entirely, the
    /// maintenance shell counted Status &lt;&gt; 'Closed', and the driver dashboard counted
    /// Status = 'Open'. Three screens, three different ideas of what "still open" means.
    ///
    /// Nothing anywhere UPDATEd the table, so every report was open forever.
    ///
    /// The rules now live here once. Same argument as TicketService (register D-09):
    /// one service, several entry points, behaviour that cannot drift apart.
    ///
    /// STATUS VOCABULARY
    ///   Open        reported, nobody has picked it up
    ///   In Progress acknowledged, being dealt with
    ///   Resolved    finished - ResolvedByUserID, ResolvedAt and ResolutionNotes are set
    /// 'Closed' is treated as a synonym for Resolved so rows written by an earlier build
    /// still read as finished.
    ///
    /// WHO OWNS WHAT
    /// Breakdown and Fuel Problem are mechanical: the Maintenance Staff queue. Delay,
    /// Accident and Other are operational and belong to the System Administrator, who is
    /// the depot manager after the spec 1.2 consolidation. The administrator's queue can
    /// see every type but acts only on the operational ones; the maintenance queue is
    /// filtered to the two it can act on.
    /// </summary>
    public static class DriverReportService
    {
        public const string StatusOpen = "Open";
        public const string StatusInProgress = "In Progress";
        public const string StatusResolved = "Resolved";

        /// <summary>The types Maintenance Staff can actually do something about.</summary>
        public static readonly string[] MechanicalTypes = { "Breakdown", "Fuel Problem" };

        /// <summary>
        /// The types the System Administrator picks up and resolves on
        /// DepotManager/IssueReports.aspx (group decision, November 2026). Before this,
        /// nobody could resolve them, so they stayed Open for ever.
        /// </summary>
        public static readonly string[] OperationalTypes = { "Delay", "Accident", "Other" };

        /// <summary>Every type the driver's Report Issue form offers.</summary>
        public static readonly string[] AllTypes =
            { "Breakdown", "Fuel Problem", "Delay", "Accident", "Other" };

        /// <summary>
        /// The one definition of "not finished", used by every counter and every queue.
        /// Written as SQL rather than a status list so the three shells cannot disagree
        /// about whether an In Progress report is still open. It is.
        /// </summary>
        public const string UnresolvedSql =
            "ISNULL(Status, 'Open') NOT IN ('Resolved', 'Closed')";

        private static string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString; }
        }

        // ==================================================================
        //  QUEUES
        // ==================================================================

        /// <summary>
        /// The issue queue for one portal.
        /// </summary>
        /// <param name="types">
        /// Report types this portal owns, or null for every type.
        /// </param>
        /// <param name="statusFilter">
        /// "OPEN" (Open + In Progress), "RESOLVED", a single status, or "ALL".
        /// </param>
        public static DataTable GetQueue(IEnumerable<string> types, string statusFilter)
        {
            var where = new List<string>();
            var parameters = new List<SqlParameter>();

            // Types are turned into named parameters rather than pasted into the SQL:
            // the list is ours, but a hand-built IN clause is how injection gets in later.
            if (types != null)
            {
                var names = new List<string>();
                int i = 0;
                foreach (string type in types)
                {
                    string name = "@Type" + i.ToString(CultureInfo.InvariantCulture);
                    names.Add(name);
                    parameters.Add(new SqlParameter(name, SqlDbType.VarChar, 100) { Value = type });
                    i++;
                }

                if (names.Count == 0) return new DataTable();   // owns nothing, shows nothing
                where.Add("r.ReportType IN (" + string.Join(", ", names) + ")");
            }

            switch ((statusFilter ?? "OPEN").ToUpperInvariant())
            {
                case "ALL":
                    break;
                case "RESOLVED":
                    where.Add("NOT (" + UnresolvedSql.Replace("Status", "r.Status") + ")");
                    break;
                case "OPEN":
                    where.Add(UnresolvedSql.Replace("Status", "r.Status"));
                    break;
                default:
                    where.Add("ISNULL(r.Status, 'Open') = @Status");
                    parameters.Add(new SqlParameter("@Status", SqlDbType.VarChar, 50) { Value = statusFilter });
                    break;
            }

            string query = @"
                SELECT r.ReportID,
                       r.ReportType,
                       r.Description,
                       r.ReportDate,
                       ISNULL(r.Status, 'Open')    AS Status,
                       driver.FullName             AS DriverName,
                       b.BusNumber,
                       rt.RouteName,
                       s.DepartureDate,
                       r.ResolvedAt,
                       r.ResolutionNotes,
                       resolver.FullName           AS ResolvedByName
                FROM   dbo.DriverReports r
                       INNER JOIN dbo.Drivers d      ON d.DriverID = r.DriverID
                       INNER JOIN dbo.Users   driver ON driver.UserID = d.UserID
                       LEFT  JOIN dbo.Schedules s    ON s.ScheduleID = r.ScheduleID
                       LEFT  JOIN dbo.Buses     b    ON b.BusID = s.BusID
                       LEFT  JOIN dbo.Routes    rt   ON rt.RouteID = s.RouteID
                       LEFT  JOIN dbo.Users resolver ON resolver.UserID = r.ResolvedByUserID"
                + (where.Count == 0 ? string.Empty : "\n                WHERE  " + string.Join("\n                  AND  ", where))
                + @"
                ORDER BY CASE WHEN " + UnresolvedSql.Replace("Status", "r.Status") + @" THEN 0 ELSE 1 END,
                         r.ReportDate DESC";

            return Fill(query, parameters);
        }

        /// <summary>Every report one driver has filed, newest first - their own history.</summary>
        public static DataTable GetDriverHistory(int driverId)
        {
            const string query = @"
                SELECT r.ReportID,
                       r.ReportType,
                       r.Description,
                       r.ReportDate,
                       ISNULL(r.Status, 'Open')  AS Status,
                       rt.RouteName,
                       s.DepartureDate,
                       r.ResolvedAt,
                       r.ResolutionNotes,
                       resolver.FullName         AS ResolvedByName
                FROM   dbo.DriverReports r
                       LEFT JOIN dbo.Schedules s    ON s.ScheduleID = r.ScheduleID
                       LEFT JOIN dbo.Routes    rt   ON rt.RouteID = s.RouteID
                       LEFT JOIN dbo.Users resolver ON resolver.UserID = r.ResolvedByUserID
                WHERE  r.DriverID = @DriverID
                ORDER BY r.ReportDate DESC";

            return Fill(query, new List<SqlParameter>
            {
                new SqlParameter("@DriverID", SqlDbType.Int) { Value = driverId }
            });
        }

        // ==================================================================
        //  COUNTERS
        // ==================================================================

        /// <summary>Unresolved reports, optionally narrowed to one portal's types.</summary>
        public static int CountUnresolved(IEnumerable<string> types)
        {
            var parameters = new List<SqlParameter>();
            string typeClause = string.Empty;

            if (types != null)
            {
                var names = new List<string>();
                int i = 0;
                foreach (string type in types)
                {
                    string name = "@Type" + i.ToString(CultureInfo.InvariantCulture);
                    names.Add(name);
                    parameters.Add(new SqlParameter(name, SqlDbType.VarChar, 100) { Value = type });
                    i++;
                }
                if (names.Count == 0) return 0;
                typeClause = " AND ReportType IN (" + string.Join(", ", names) + ")";
            }

            return Scalar("SELECT COUNT(*) FROM dbo.DriverReports WHERE " + UnresolvedSql + typeClause,
                          parameters);
        }

        /// <summary>Unresolved reports filed by one driver - their dashboard tile.</summary>
        public static int CountUnresolvedForDriver(int driverId)
        {
            return Scalar(
                "SELECT COUNT(*) FROM dbo.DriverReports WHERE DriverID = @DriverID AND " + UnresolvedSql,
                new List<SqlParameter> { new SqlParameter("@DriverID", SqlDbType.Int) { Value = driverId } });
        }

        // ==================================================================
        //  ACTIONS
        // ==================================================================

        /// <summary>
        /// Open -> In Progress. Someone has picked the report up. Deliberately does not
        /// record who: acknowledging is not resolving, and a half-filled resolution would
        /// tell the driver the job is done when it is not.
        /// </summary>
        public static bool Acknowledge(int reportId, IEnumerable<string> allowedTypes, out string message)
        {
            const string query = @"
                UPDATE dbo.DriverReports
                   SET Status = @InProgress
                 WHERE ReportID = @ReportID
                   AND ISNULL(Status, 'Open') = 'Open'";

            int rows = Execute(query, reportId, allowedTypes, new List<SqlParameter>
            {
                new SqlParameter("@InProgress", SqlDbType.VarChar, 50) { Value = StatusInProgress }
            });

            if (rows == 0)
            {
                message = "That report could not be picked up - it may already be in progress or resolved.";
                return false;
            }

            AuditLog.Write("Acknowledged driver report #" + reportId);
            message = "Report marked as in progress. The driver sees the new status straight away.";
            return true;
        }

        /// <summary>
        /// Open or In Progress -> Resolved, with the note the driver will read.
        /// The status, the note, who and when are written in ONE statement, so a resolved
        /// report can never exist without an explanation attached to it.
        /// </summary>
        public static bool Resolve(int reportId, string notes, int resolvedByUserId,
                                   IEnumerable<string> allowedTypes, out string message)
        {
            if (string.IsNullOrWhiteSpace(notes))
            {
                message = "Say what was done before resolving - this note is what the driver is shown.";
                return false;
            }

            notes = notes.Trim();
            if (notes.Length > 500) notes = notes.Substring(0, 500);

            const string query = @"
                UPDATE dbo.DriverReports
                   SET Status           = @Resolved,
                       ResolutionNotes  = @Notes,
                       ResolvedByUserID = @UserID,
                       ResolvedAt       = GETDATE()
                 WHERE ReportID = @ReportID
                   AND ISNULL(Status, 'Open') NOT IN ('Resolved', 'Closed')";

            int rows = Execute(query, reportId, allowedTypes, new List<SqlParameter>
            {
                new SqlParameter("@Resolved", SqlDbType.VarChar, 50) { Value = StatusResolved },
                new SqlParameter("@Notes", SqlDbType.VarChar, 500) { Value = notes },
                new SqlParameter("@UserID", SqlDbType.Int) { Value = resolvedByUserId }
            });

            if (rows == 0)
            {
                message = "That report could not be resolved - someone may have resolved it already.";
                return false;
            }

            AuditLog.Write("Resolved driver report #" + reportId + ": " + notes);
            message = "Report resolved. The driver now sees this note against it.";
            return true;
        }

        /// <summary>
        /// Reopens a resolved report and clears the resolution. Used when a driver reports
        /// the same fault again - reopening keeps one thread instead of starting a second.
        /// </summary>
        public static bool Reopen(int reportId, IEnumerable<string> allowedTypes, out string message)
        {
            const string query = @"
                UPDATE dbo.DriverReports
                   SET Status           = @Open,
                       ResolutionNotes  = NULL,
                       ResolvedByUserID = NULL,
                       ResolvedAt       = NULL
                 WHERE ReportID = @ReportID
                   AND ISNULL(Status, 'Open') IN ('Resolved', 'Closed')";

            int rows = Execute(query, reportId, allowedTypes, new List<SqlParameter>
            {
                new SqlParameter("@Open", SqlDbType.VarChar, 50) { Value = StatusOpen }
            });

            if (rows == 0)
            {
                message = "That report is not resolved, so there is nothing to reopen.";
                return false;
            }

            AuditLog.Write("Reopened driver report #" + reportId);
            message = "Report reopened. It is back on the queue as Open.";
            return true;
        }

        // ==================================================================
        //  PLUMBING
        // ==================================================================

        /// <summary>
        /// Runs an UPDATE with the caller's parameters plus @ReportID, and - this is the
        /// point of the method - an extra type restriction taken from the portal the
        /// request came from. The buttons are only rendered on rows a portal owns, but a
        /// posted CommandArgument can name any ReportID, so the guard is in the WHERE
        /// clause: maintenance staff cannot resolve an accident report by crafting a post.
        /// </summary>
        private static int Execute(string query, int reportId, IEnumerable<string> allowedTypes,
                                   List<SqlParameter> parameters)
        {
            if (allowedTypes != null)
            {
                var names = new List<string>();
                int i = 0;
                foreach (string type in allowedTypes)
                {
                    string name = "@Allowed" + i.ToString(CultureInfo.InvariantCulture);
                    names.Add(name);
                    parameters.Add(new SqlParameter(name, SqlDbType.VarChar, 100) { Value = type });
                    i++;
                }
                if (names.Count == 0) return 0;
                query += "\n                   AND ReportType IN (" + string.Join(", ", names) + ")";
            }

            parameters.Add(new SqlParameter("@ReportID", SqlDbType.Int) { Value = reportId });

            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.AddRange(parameters.ToArray());
                con.Open();
                return cmd.ExecuteNonQuery();
            }
        }

        private static DataTable Fill(string query, List<SqlParameter> parameters)
        {
            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(query, con))
            {
                if (parameters != null) cmd.Parameters.AddRange(parameters.ToArray());

                using (var adapter = new SqlDataAdapter(cmd))
                {
                    var table = new DataTable();
                    adapter.Fill(table);
                    return table;
                }
            }
        }

        private static int Scalar(string query, List<SqlParameter> parameters)
        {
            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(query, con))
            {
                if (parameters != null) cmd.Parameters.AddRange(parameters.ToArray());
                con.Open();

                object value = cmd.ExecuteScalar();
                return value == null || value == DBNull.Value ? 0 : Convert.ToInt32(value);
            }
        }

        // ==================================================================
        //  PRESENTATION HELPERS (called from data-binding expressions)
        // ==================================================================

        /// <summary>
        /// The resolution cell on every queue and on the driver's own history: the note,
        /// who wrote it and when, or an honest "not resolved yet" while it is open.
        /// Everything from the database is HTML-encoded - a resolution note typed by a
        /// technician must not be able to inject markup.
        /// </summary>
        public static string ResolutionCell(object notes, object resolvedBy, object resolvedAt)
        {
            string text = Convert.ToString(notes);

            if (string.IsNullOrWhiteSpace(text))
                return "<span class=\"muted-cell\">Not resolved yet</span>";

            string who = Convert.ToString(resolvedBy);
            string when = resolvedAt == null || resolvedAt == DBNull.Value
                ? string.Empty
                : Convert.ToDateTime(resolvedAt).ToString("dd MMM yyyy, HH:mm", CultureInfo.CurrentCulture);

            string by = string.IsNullOrWhiteSpace(who) && string.IsNullOrEmpty(when)
                ? string.Empty
                : "<br /><span class=\"muted-cell\">"
                  + HttpUtility.HtmlEncode(string.IsNullOrWhiteSpace(who) ? "Depot" : who)
                  + (string.IsNullOrEmpty(when) ? string.Empty : " &middot; " + HttpUtility.HtmlEncode(when))
                  + "</span>";

            return HttpUtility.HtmlEncode(text) + by;
        }

        /// <summary>
        /// The trip a report was filed against, or a plain note that it was not tied to
        /// one. ScheduleID is nullable and the form lets the driver skip it.
        /// </summary>
        public static string TripCell(object routeName, object departureDate)
        {
            string route = Convert.ToString(routeName);
            if (string.IsNullOrWhiteSpace(route))
                return "<span class=\"muted-cell\">No trip selected</span>";

            string date = departureDate == null || departureDate == DBNull.Value
                ? string.Empty
                : Convert.ToDateTime(departureDate).ToString("dd MMM yyyy", CultureInfo.CurrentCulture);

            return HttpUtility.HtmlEncode(route)
                 + (string.IsNullOrEmpty(date)
                        ? string.Empty
                        : "<br /><span class=\"muted-cell\">" + HttpUtility.HtmlEncode(date) + "</span>");
        }

        /// <summary>True while the report has not been resolved - drives which buttons show.</summary>
        public static bool IsUnresolved(object status)
        {
            string text = Convert.ToString(status);
            if (string.IsNullOrWhiteSpace(text)) return true;

            text = text.Trim();
            return !text.Equals(StatusResolved, StringComparison.OrdinalIgnoreCase)
                && !text.Equals("Closed", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>True for a Delay, Accident or Other report - the administrator's types.</summary>
        public static bool IsOperational(object reportType)
        {
            string text = Convert.ToString(reportType);
            if (string.IsNullOrWhiteSpace(text)) return false;

            text = text.Trim();
            foreach (string type in OperationalTypes)
            {
                if (text.Equals(type, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        /// <summary>True only while nobody has picked the report up.</summary>
        public static bool IsNew(object status)
        {
            string text = Convert.ToString(status);
            return string.IsNullOrWhiteSpace(text)
                || text.Trim().Equals(StatusOpen, StringComparison.OrdinalIgnoreCase);
        }
    }
}
