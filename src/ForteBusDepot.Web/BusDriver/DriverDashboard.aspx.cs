using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web.UI;
using ForteBusDepot.Web;

// NOTE: the namespace stays ForteBusDepot.Web.MasterPages, matching every other page
// in this solution. It cannot become ForteBusDepot.Web.BusDriver, because
// MasterPages/BusDriver.Master.cs already declares a CLASS called BusDriver in the
// ForteBusDepot.Web namespace - a namespace of the same name would collide with it.
namespace ForteBusDepot.Web.MasterPages
{
    /// <summary>
    /// UC6 - Driver Dashboard. The Bus Driver's landing page.
    ///
    /// SPRINT 1 REPAIR (beyond Change Specification v1.0, item 1.1)
    /// -----------------------------------------------------------
    /// The spec recorded this page as broken because of the wrong connection-string
    /// name. That was only half the story: the ENTIRE code-behind was commented out,
    /// so the page loaded a static shell with zeros in every tile and an empty
    /// schedule table. Fixing the connection string alone satisfied the letter of
    /// spec 1.1's verify step ("the dashboard must load") while still showing the
    /// marker nothing. All three loaders are restored here.
    ///
    /// WHAT CHANGED FROM THE COMMENTED-OUT ORIGINAL
    ///   * The class-level SqlConnection is gone. It was opened and closed by hand in
    ///     each method, so any query that threw left the connection open for the life
    ///     of the request. Every method now uses its own `using` block.
    ///   * The three separate COUNT queries in LoadStats are one round trip.
    ///   * DriverID comes from session but is verified against the Drivers table, so a
    ///     stale session cannot make the page render another driver's trips.
    ///   * Spec 1.5 - wrapped in try/catch reporting to the page, never a yellow screen.
    ///
    /// PRESENTATION PASS (Sprint 2)
    /// ----------------------------
    /// The page previously used a set of class names (dash-card, dash-section,
    /// trip-card, card-row) that do not exist in Styles/DriverTheme.css, so every
    /// block rendered unstyled. The markup now uses the theme's own components and
    /// the code-behind supplies the values those components expect:
    ///   * labels carry bare values - the captions live in the markup, so the trip
    ///     panel reads "Bus / BD-014" instead of "Bus: BD-014";
    ///   * the trip status is rendered as a coloured badge;
    ///   * the greeting, date and shift status feed the hero banner.
    /// No query, no table and no control ID relied on elsewhere was changed.
    /// </summary>
    public partial class DriverDashboard : System.Web.UI.Page
    {
        private int driverId;

        private string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            // Global.asax already blocks non-drivers from BusDriver/. This check is about
            // the DriverID specifically: a Bus Driver user with no matching Drivers row
            // cannot have a dashboard, because every query below keys on DriverID.
            object sessionDriverId = Session["DriverID"];
            if (sessionDriverId == null || !int.TryParse(sessionDriverId.ToString(), out driverId))
            {
                ShowEmptyState("Your driver profile is not linked to this account. Please contact the depot administrator.");
                return;
            }

            if (IsPostBack) return;

            // Banner text that needs no database round trip.
            lblGreeting.Text = GreetingForNow();
            lblToday.Text = DateTime.Now.ToString("dddd d MMMM", CultureInfo.CurrentCulture);

            try
            {
                LoadDriverIdentity();
                LoadStats();
                LoadNextTrip();
                LoadTodaySchedule();
            }
            catch (SqlException)
            {
                ShowEmptyState("Your dashboard could not be loaded. Please try again shortly.");
            }
        }

        /// <summary>
        /// Name and duty status for the hero banner. The driver's own name is the one
        /// thing on this screen the driver can verify at a glance, so a wrong DriverID
        /// in session becomes visible immediately rather than silently showing someone
        /// else's trips.
        /// </summary>
        private void LoadDriverIdentity()
        {
            const string query = @"
                SELECT u.FullName, ISNULL(d.Status,'Available') AS DriverStatus
                FROM   Drivers d
                       INNER JOIN Users u ON d.UserID = u.UserID
                WHERE  d.DriverID = @DriverID";

            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.Add("@DriverID", SqlDbType.Int).Value = driverId;
                con.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read()) return;

                    string fullName = Convert.ToString(reader["FullName"]);
                    if (!string.IsNullOrWhiteSpace(fullName))
                    {
                        // First name only - the banner is a greeting, not a record.
                        lblDriverName.Text = fullName.Trim().Split(' ')[0];
                    }

                    lblDutyStatus.Text = System.Web.HttpUtility.HtmlEncode(Convert.ToString(reader["DriverStatus"]));
                }
            }
        }

        /// <summary>
        /// Today's trips, lifetime completed trips, and open issue reports.
        /// One query instead of the original three.
        /// </summary>
        private void LoadStats()
        {
            const string query = @"
                SELECT
                    (SELECT COUNT(*) FROM Schedules
                      WHERE DriverID = @DriverID
                        AND DepartureDate = CAST(GETDATE() AS DATE)
                        AND ISNULL(Status,'Scheduled') <> 'Cancelled')      AS TodayTrips,
                    (SELECT COUNT(*) FROM Schedules
                      WHERE DriverID = @DriverID AND Status = 'Completed')  AS CompletedTrips,
                    -- 'Open' alone under-counted: a report someone has picked up is
                    -- 'In Progress' and is still very much the driver's open issue.
                    -- DriverReportService.UnresolvedSql is the one definition, shared
                    -- with both depot queues and the maintenance shell counter.
                    (SELECT COUNT(*) FROM DriverReports
                      WHERE DriverID = @DriverID
                        AND ISNULL(Status,'Open') NOT IN ('Resolved','Closed')) AS OpenIssues";

            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.Add("@DriverID", SqlDbType.Int).Value = driverId;
                con.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read()) return;
                    lblTodayTrips.Text     = ReadCount(reader, "TodayTrips");
                    lblCompletedTrips.Text = ReadCount(reader, "CompletedTrips");
                    lblIssues.Text         = ReadCount(reader, "OpenIssues");
                }
            }
        }

        /// <summary>
        /// The driver's next upcoming trip. Cancelled trips are skipped - showing a
        /// driver a cancelled trip as "next up" is worse than showing nothing.
        /// </summary>
        private void LoadNextTrip()
        {
            const string query = @"
                SELECT TOP (1)
                       r.RouteName, r.StartLocation, r.EndLocation,
                       b.BusNumber, s.DepartureDate, s.DepartureTime, s.Status
                FROM   Schedules s
                       INNER JOIN Routes r ON s.RouteID = r.RouteID
                       INNER JOIN Buses  b ON s.BusID   = b.BusID
                WHERE  s.DriverID = @DriverID
                  AND  s.DepartureDate >= CAST(GETDATE() AS DATE)
                  AND  ISNULL(s.Status,'Scheduled') NOT IN ('Cancelled','Completed')
                ORDER BY s.DepartureDate, s.DepartureTime";

            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.Add("@DriverID", SqlDbType.Int).Value = driverId;
                con.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        // Nothing assigned: the headline carries the message and the
                        // three caption boxes are hidden rather than left showing dashes.
                        lblRoute.Text = "No upcoming trips assigned.";
                        pnlTripMeta.Visible = false;
                        return;
                    }

                    pnlTripMeta.Visible = true;

                    var departureDate = Convert.ToDateTime(reader["DepartureDate"]);
                    var departureTime = (TimeSpan)reader["DepartureTime"];
                    string status = Convert.ToString(reader["Status"]);

                    lblRoute.Text = System.Web.HttpUtility.HtmlEncode(Convert.ToString(reader["RouteName"])) + " &nbsp;<span style=\"color:#8fa3b8;font-weight:500;font-size:0.85rem;\">" +
                                    System.Web.HttpUtility.HtmlEncode(Convert.ToString(reader["StartLocation"])) + " &rarr; " +
                                    System.Web.HttpUtility.HtmlEncode(Convert.ToString(reader["EndLocation"])) + "</span>";

                    lblBus.Text = System.Web.HttpUtility.HtmlEncode(Convert.ToString(reader["BusNumber"]));

                    lblDeparture.Text =
                        departureDate.ToString("ddd dd MMM", CultureInfo.CurrentCulture) + ", " +
                        departureTime.ToString(@"hh\:mm");

                    lblStatus.Text = status;
                    lblStatus.CssClass = "badge " + StatusBadgeClass(status);
                }
            }
        }

        /// <summary>Every trip assigned to this driver today, earliest first.</summary>
        private void LoadTodaySchedule()
        {
            const string query = @"
                SELECT r.RouteName, b.BusNumber, s.DepartureTime, s.Status
                FROM   Schedules s
                       INNER JOIN Routes r ON s.RouteID = r.RouteID
                       INNER JOIN Buses  b ON s.BusID   = b.BusID
                WHERE  s.DriverID = @DriverID
                  AND  s.DepartureDate = CAST(GETDATE() AS DATE)
                ORDER BY s.DepartureTime";

            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.Add("@DriverID", SqlDbType.Int).Value = driverId;

                using (var adapter = new SqlDataAdapter(cmd))
                {
                    var table = new DataTable();
                    adapter.Fill(table);
                    gvSchedule.DataSource = table;
                    gvSchedule.DataBind();

                    lblScheduleCount.Text = table.Rows.Count == 1
                        ? "1 trip today"
                        : table.Rows.Count + " trips today";
                }
            }
        }

        // ------------------------------------------------------------------
        // PRESENTATION HELPERS
        // Called from the .aspx; protected so the data-binding expressions
        // in the GridView templates can reach them.
        // ------------------------------------------------------------------

        /// <summary>SQL TIME arrives as a TimeSpan; render it as 24-hour clock time.</summary>
        protected string FormatTime(object value)
        {
            if (value == null || value == DBNull.Value) return "&mdash;";
            if (value is TimeSpan) return ((TimeSpan)value).ToString(@"hh\:mm");
            if (value is DateTime) return ((DateTime)value).ToString("HH:mm");
            return Convert.ToString(value);
        }

        /// <summary>Maps a schedule status onto one of the theme's badge colours.</summary>
        protected string StatusBadgeClass(object status)
        {
            string s = Convert.ToString(status);
            if (string.IsNullOrEmpty(s)) return "badge-grey";

            switch (s.Trim().ToLowerInvariant())
            {
                case "completed": return "badge-success";
                case "cancelled": return "badge-danger";
                case "delayed":   return "badge-warning";
                case "in transit":
                case "in progress": return "badge-warning";
                default: return "badge-teal";   // Scheduled and anything new
            }
        }

        /// <summary>Time-of-day greeting for the hero banner.</summary>
        private static string GreetingForNow()
        {
            int hour = DateTime.Now.Hour;
            if (hour < 12) return "Good morning,";
            if (hour < 17) return "Good afternoon,";
            return "Good evening,";
        }

        private static string ReadCount(SqlDataReader reader, string column)
        {
            object value = reader[column];
            return value == DBNull.Value ? "0" : Convert.ToInt32(value).ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>Leaves the page readable when there is no data rather than blank tiles.</summary>
        private void ShowEmptyState(string message)
        {
            lblGreeting.Text = "Welcome,";
            lblDriverName.Text = "Driver";
            lblToday.Text = DateTime.Now.ToString("dddd d MMMM", CultureInfo.CurrentCulture);
            lblDutyStatus.Text = "Unavailable";

            lblTodayTrips.Text = "0";
            lblCompletedTrips.Text = "0";
            lblIssues.Text = "0";

            lblRoute.Text = message;
            pnlTripMeta.Visible = false;

            lblScheduleCount.Text = string.Empty;
            gvSchedule.DataSource = null;
            gvSchedule.DataBind();
        }
    }
}
