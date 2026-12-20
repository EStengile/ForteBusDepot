using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

namespace ForteBusDepot.Web.MasterPages
{
    /// <summary>
    /// System overview (Admin dashboard).
    ///
    /// CHANGE SPECIFICATION v1.0
    ///   1.5  Page_Load is wrapped so an unreachable database shows a message instead of
    ///        a yellow screen.
    ///   1.8  NO FIGURE ON THIS PAGE IS TYPED INTO THE MARKUP. The four caption lines
    ///        under the headline numbers used to read "+12 this week",
    ///        "38 active - 4 in service", "3 peak-hour express" and "May 2026 to date".
    ///        None of them came from the database, so the dashboard contradicted the
    ///        very screens it summarises - the depot has nothing near 38 buses. They are
    ///        now computed, the same treatment the maintenance and ticketing shells got.
    ///        Honest zeroes on failure; never a stand-in sample number.
    /// </summary>
    public partial class AdminDashboard : System.Web.UI.Page
    {
        private string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack) return;

            try
            {
                LoadStats();
                LoadAttention();
                LoadLogs();
            }
            catch (SqlException)
            {
                // Honest failure: the tiles keep their zeroes and say why.
                litUsersMeta.Text = litBusesMeta.Text = litRoutesMeta.Text =
                    litTicketsMeta.Text = "figures unavailable";
                litLogTag.Text = "Audit log - unavailable";
            }
        }

        // ------------------------------------------------------------------
        //  HEADLINE FIGURES
        // ------------------------------------------------------------------

        private void LoadStats()
        {
            using (var con = new SqlConnection(ConnectionString))
            {
                con.Open();

                // ---------- Registered users ----------
                // The headline is every account ever created; the caption splits it into
                // the accounts that can actually sign in and the ones UC1 has deactivated,
                // because "registered users" on its own overstates who is really working.
                int users = Scalar(con, "SELECT COUNT(*) FROM dbo.Users");
                int usersActive = Scalar(con,
                    "SELECT COUNT(*) FROM dbo.Users WHERE ISNULL(IsActive, 0) = 1");

                lblUsers.Text = users.ToString("N0", CultureInfo.CurrentCulture);
                litUsersMeta.Text = string.Format(CultureInfo.CurrentCulture,
                    "{0:N0} active - {1:N0} deactivated", usersActive, users - usersActive);

                // ---------- Fleet ----------
                int buses = Scalar(con, "SELECT COUNT(*) FROM dbo.Buses");
                int busesActive = Scalar(con,
                    "SELECT COUNT(*) FROM dbo.Buses WHERE Status = 'Active'");
                int busesInService = Scalar(con,
                    "SELECT COUNT(DISTINCT BusID) FROM dbo.Maintenance WHERE Status = 'In Progress'");

                lblBuses.Text = buses.ToString("N0", CultureInfo.CurrentCulture);
                litBusesMeta.Text = string.Format(CultureInfo.CurrentCulture,
                    "{0:N0} active - {1:N0} in service", busesActive, busesInService);

                // ---------- Routes ----------
                int routesActive = Scalar(con,
                    "SELECT COUNT(*) FROM dbo.Routes WHERE ISNULL(IsActive, 0) = 1");
                int routesTotal = Scalar(con, "SELECT COUNT(*) FROM dbo.Routes");

                lblRoutes.Text = routesActive.ToString("N0", CultureInfo.CurrentCulture);
                litRoutesMeta.Text = routesTotal == routesActive
                    ? string.Format(CultureInfo.CurrentCulture, "all {0:N0} route(s) in service", routesTotal)
                    : string.Format(CultureInfo.CurrentCulture, "of {0:N0} route(s) defined", routesTotal);

                // ---------- Tickets ----------
                // Cancelled and refunded tickets are excluded, matching SalesReport, so the
                // two screens cannot disagree about how many tickets the depot has sold.
                const string soldFilter = " WHERE ISNULL(PaymentStatus, 'Paid') NOT IN ('Cancelled', 'Refunded')";
                int tickets = Scalar(con, "SELECT COUNT(*) FROM dbo.Tickets" + soldFilter);

                DateTime monthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
                int ticketsThisMonth = Scalar(con,
                    "SELECT COUNT(*) FROM dbo.Tickets" + soldFilter + " AND BookingDate >= @From",
                    "@From", monthStart);

                lblTickets.Text = tickets.ToString("N0", CultureInfo.CurrentCulture);
                litTicketsMeta.Text = string.Format(CultureInfo.CurrentCulture,
                    "{0:N0} in {1}", ticketsThisMonth, monthStart.ToString("MMMM yyyy", CultureInfo.CurrentCulture));
            }
        }

        // ------------------------------------------------------------------
        //  NEEDS ATTENTION (operations pass)
        //  Each figure is read from the same rule the linked page uses, so the
        //  dashboard and the page it points at cannot disagree.
        // ------------------------------------------------------------------

        /// <summary>A trip still not started this many minutes after departure is late.</summary>
        private const int LateStartMinutes = 15;

        private void LoadAttention()
        {
            var items = new System.Collections.Generic.List<string>();

            using (var con = new SqlConnection(ConnectionString))
            {
                con.Open();

                // Buses whose LATEST inspection failed a critical item.
                int unroadworthy = SafeScalar(con, @"
                    SELECT COUNT(*)
                    FROM   Buses b
                           CROSS APPLY (SELECT TOP (1) m.ConditionRating
                                        FROM   Maintenance m
                                        WHERE  m.BusID = b.BusID AND m.MaintenanceType = 'Inspection'
                                        ORDER BY m.MaintenanceDate DESC, m.MaintenanceID DESC) li
                    WHERE  ISNULL(b.Status, 'Active') <> 'Retired'
                      AND  li.ConditionRating IN ('Unroadworthy', 'Out of Service')");
                AddItem(items, unroadworthy, "is-crit",
                    "bus is unroadworthy at its last inspection", "buses are unroadworthy at their last inspection",
                    "~/AdminPages/FleetCondition.aspx", "Fleet condition");

                // Fuel entries the system could not verify on its own.
                int flaggedFuel = SafeScalar(con,
                    "SELECT COUNT(*) FROM FuelLogs WHERE VerificationStatus = 'Flagged'");
                AddItem(items, flaggedFuel, "is-warn",
                    "fuel entry is waiting for your review", "fuel entries are waiting for your review",
                    "~/DepotManager/FuelReports.aspx", "Review fuel");

                // Buses whose current next-service date has passed
                // (MaintenanceView.CurrentServiceSql), whatever the job's status.
                int overdue = SafeScalar(con, MaintenanceView.OverdueCountSql);
                AddItem(items, overdue, "is-warn",
                    "service is overdue", "services are overdue",
                    "~/DepotManager/GenerateReports.aspx?report=MAINTENANCE", "Maintenance report");

                // Today's trips still not started well after departure.
                int lateStarts = SafeScalar(con, @"
                    SELECT COUNT(*) FROM Schedules
                    WHERE  DepartureDate = CAST(GETDATE() AS DATE)
                      AND  ISNULL(Status, 'Scheduled') = 'Scheduled'
                      AND  DATEADD(MINUTE, @Late, CAST(DepartureDate AS DATETIME) + CAST(DepartureTime AS DATETIME)) < GETDATE()",
                    "@Late", LateStartMinutes);
                AddItem(items, lateStarts, "is-crit",
                    "trip today has not been started " + LateStartMinutes + " minutes after departure",
                    "trips today have not been started " + LateStartMinutes + " minutes after departure",
                    "~/DepotManager/AssignSchedules.aspx", "Schedules");

                // Driver reports nobody has resolved.
                int openIssues = SafeScalar(con,
                    "SELECT COUNT(*) FROM DriverReports WHERE ISNULL(Status, 'Open') NOT IN ('Resolved', 'Closed')");
                AddItem(items, openIssues, "is-warn",
                    "driver issue report is unresolved", "driver issue reports are unresolved",
                    "~/DepotManager/IssueReports.aspx", "Issue reports");
            }

            litAttentionTag.Text = items.Count == 0 ? "All clear" : items.Count + " to look at";
            litAttention.Text = items.Count == 0
                ? "<p class=\"attention-clear\">Nothing needs attention right now.</p>"
                : "<ul class=\"attention-list\">" + string.Join(string.Empty, items) + "</ul>";
        }

        private void AddItem(System.Collections.Generic.List<string> items, int count, string css,
                             string singular, string plural, string url, string linkText)
        {
            if (count <= 0) return;

            items.Add(string.Format(CultureInfo.CurrentCulture,
                "<li class=\"{0}\"><a href=\"{1}\"><span class=\"attention-count\">{2:N0}</span>"
                + "<span class=\"attention-text\">{3}</span><span class=\"attention-go\">{4} &rarr;</span></a></li>",
                css, ResolveUrl(url), count,
                System.Web.HttpUtility.HtmlEncode(count == 1 ? singular : plural),
                System.Web.HttpUtility.HtmlEncode(linkText)));
        }

        /// <summary>
        /// A count that may depend on a column added by 04_Sprint3_OperationsPass.sql.
        /// If that script has not been run the item is simply left out, rather than
        /// taking the whole dashboard down.
        /// </summary>
        private static int SafeScalar(SqlConnection connection, string query,
                                      string parameterName = null, object parameterValue = null)
        {
            try { return Scalar(connection, query, parameterName, parameterValue); }
            catch (SqlException) { return 0; }
        }

        // ------------------------------------------------------------------
        //  RECENT ACTIVITY
        // ------------------------------------------------------------------

        private void LoadLogs()
        {
            const string query = @"SELECT TOP (10) ISNULL(a.ActionPerformed, 'System activity') AS Action,
                ISNULL(CONVERT(varchar(16), a.ActionDate, 120), '') AS Date,
                ISNULL(u.FullName, 'System') AS [User]
                FROM dbo.AuditLogs a LEFT JOIN dbo.Users u ON u.UserID = a.UserID
                ORDER BY a.ActionDate DESC, a.LogID DESC";

            using (var adapter = new SqlDataAdapter(query, ConnectionString))
            {
                var table = new DataTable();
                adapter.Fill(table);

                gvLogs.DataSource = table;
                gvLogs.DataBind();

                // The tag used to say "preview". It now says how much of the trail is shown.
                litLogTag.Text = table.Rows.Count == 0
                    ? "Audit log - no entries yet"
                    : string.Format(CultureInfo.CurrentCulture,
                        "Audit log - {0} most recent", table.Rows.Count);
            }
        }

        // ------------------------------------------------------------------
        //  HELPERS
        // ------------------------------------------------------------------

        private static int Scalar(SqlConnection connection, string query)
        {
            return Scalar(connection, query, null, null);
        }

        private static int Scalar(SqlConnection connection, string query,
                                  string parameterName, object parameterValue)
        {
            using (var command = new SqlCommand(query, connection))
            {
                if (parameterName != null)
                    command.Parameters.AddWithValue(parameterName, parameterValue);

                object value = command.ExecuteScalar();
                return value == null || value == DBNull.Value ? 0 : Convert.ToInt32(value);
            }
        }
    }
}
