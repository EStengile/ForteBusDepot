using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web.UI;
using System.Web.UI.WebControls;
using ForteBusDepot.Web;

namespace ForteBusDepot.Web.MasterPages
{
    /// <summary>
    /// The driver's trip list.
    ///
    /// CHANGE SPECIFICATION v2.0 ADDENDUM A, sections A1 and A2
    /// -------------------------------------------------------
    ///   * Opens on TODAY rather than on every trip the driver has ever done - the
    ///     landing view is the one they actually need (section A1).
    ///   * Start trip / Complete trip drive Schedules.Status. Starting a trip is what
    ///     switches on position sharing; completing it closes the loop that
    ///     route-completion and driver-performance reporting need (section A2).
    ///   * A driver can only be on one bus at a time, so starting a second trip while
    ///     one is running is refused and names the trip already in progress.
    ///
    /// Status values used here: Scheduled -> InProgress -> Completed. 'InProgress' is
    /// new in Sprint 2; AssignSchedules lists it too so an administrator editing a
    /// running trip cannot silently reset it.
    ///
    /// OPERATIONS PASS (October 2026) - NO EARLY START
    /// -----------------------------------------------
    /// A driver could start a trip at any time, hours before it was due, which put a
    /// bus on the passenger map that had not left the depot. Start trip is now refused
    /// until DepartureDate + DepartureTime (less EarlyStartMinutes, currently zero):
    ///   * prevention - before that time the button is not offered at all; the row
    ///     shows when it opens, and the page reloads itself at that moment;
    ///   * the rule is ALSO in the UPDATE's WHERE clause, because a posted command can
    ///     name any trip at any time - the database is where it is enforced.
    /// Start and Complete now record StartedAt and CompletedAt, so the reports can show
    /// punctuality, not just a status. Prerequisite: 04_Sprint3_OperationsPass.sql.
    /// </summary>
    public partial class MySchedule : System.Web.UI.Page
    {
        private string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString; }
        }

        private int _driverId;

        /// <summary>
        /// How many minutes before departure Start trip opens. Zero: a trip cannot be
        /// started before its allocated time. Change here only, if the depot agrees a
        /// grace window - the button, the label and the database guard all read it.
        /// </summary>
        private const int EarlyStartMinutes = 0;

        protected void Page_Load(object sender, EventArgs e)
        {
            object sessionDriver = Session["DriverID"];
            if (sessionDriver == null || !int.TryParse(Convert.ToString(sessionDriver), out _driverId))
            {
                Response.Redirect("~/Login.aspx");
                return;
            }

            if (IsPostBack) return;

            try
            {
                ddlFilter.SelectedValue = "TODAY";
                LoadSchedule("TODAY");
                LoadActiveTrip();
                LoadMapTrip();
            }
            catch (SqlException)
            {
                ShowMessage("Your schedule could not be loaded. Check the database connection.");
            }
        }

        protected void ddlFilter_SelectedIndexChanged(object sender, EventArgs e)
        {
            try
            {
                LoadSchedule(ddlFilter.SelectedValue);
                LoadActiveTrip();
                LoadMapTrip();
            }
            catch (SqlException)
            {
                ShowMessage("Your schedule could not be loaded. Please try again.");
            }
        }

        // ------------------------------------------------------------------
        //  START AND COMPLETE
        // ------------------------------------------------------------------

        protected void gvMySchedule_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            int scheduleId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out scheduleId)) return;

            try
            {
                if (e.CommandName == "StartTrip") StartTrip(scheduleId);
                else if (e.CommandName == "CompleteTrip") CompleteTrip(scheduleId);

                LoadSchedule(ddlFilter.SelectedValue);
                LoadActiveTrip();
                LoadMapTrip();
            }
            catch (SqlException)
            {
                ShowMessage("That could not be saved. Please try again.");
            }
        }

        private void StartTrip(int scheduleId)
        {
            string running = FindRunningTrip(scheduleId);
            if (running != null)
            {
                ShowMessage("You are already on " + running + ". Complete that trip before starting another.");
                return;
            }

            // Operations pass - not before the allocated time. Checked here for a clear
            // message, and again in the UPDATE below, which is the real guard.
            DateTime? departs = GetDeparture(scheduleId);
            if (departs.HasValue && departs.Value.AddMinutes(-EarlyStartMinutes) > DateTime.Now)
            {
                ShowMessage("This trip departs at " + DescribeDeparture(departs.Value)
                            + ". You can start it from then, not before.");
                return;
            }

            int changed = Execute(
                @"UPDATE Schedules
                     SET Status = 'InProgress',
                         StartedAt = GETDATE()
                   WHERE ScheduleID = @ID
                     AND DriverID   = @DriverID
                     AND ISNULL(Status,'Scheduled') = 'Scheduled'
                     AND CAST(DepartureDate AS DATETIME) + CAST(DepartureTime AS DATETIME)
                         <= DATEADD(MINUTE, " + EarlyStartMinutes.ToString(CultureInfo.InvariantCulture) + @", GETDATE())",
                scheduleId);

            if (changed == 0)
            {
                ShowMessage("That trip could not be started - it may have been cancelled, already started, "
                            + "or it is not yet its departure time.");
                return;
            }

            AuditLog.Write("Driver " + _driverId + " started trip " + scheduleId);
            ShowMessage("Trip started. Passengers can now see where the bus is.");
        }

        private void CompleteTrip(int scheduleId)
        {
            int changed = Execute(
                @"UPDATE Schedules
                     SET Status = 'Completed',
                         CompletedAt = GETDATE()
                   WHERE ScheduleID = @ID
                     AND DriverID   = @DriverID
                     AND ISNULL(Status,'Scheduled') = 'InProgress'",
                scheduleId);

            if (changed == 0)
            {
                ShowMessage("That trip could not be completed - it does not appear to be running.");
                return;
            }

            AuditLog.Write("Driver " + _driverId + " completed trip " + scheduleId);
            ShowMessage("Trip completed. Position sharing has stopped.");
        }

        private int Execute(string sql, int scheduleId)
        {
            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.Add("@ID", SqlDbType.Int).Value = scheduleId;
                cmd.Parameters.Add("@DriverID", SqlDbType.Int).Value = _driverId;
                con.Open();
                return cmd.ExecuteNonQuery();
            }
        }

        /// <summary>The trip's departure as one DateTime, or null if it is not the driver's.</summary>
        private DateTime? GetDeparture(int scheduleId)
        {
            const string query = @"
                SELECT DepartureDate, DepartureTime
                FROM   Schedules
                WHERE  ScheduleID = @ID AND DriverID = @DriverID";

            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.Add("@ID", SqlDbType.Int).Value = scheduleId;
                cmd.Parameters.Add("@DriverID", SqlDbType.Int).Value = _driverId;
                con.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read()) return null;
                    return Combine(reader["DepartureDate"], reader["DepartureTime"]);
                }
            }
        }

        /// <summary>DATE + TIME columns as one DateTime; null when either is missing.</summary>
        private static DateTime? Combine(object date, object time)
        {
            if (date == null || date == DBNull.Value || time == null || time == DBNull.Value) return null;

            DateTime day = Convert.ToDateTime(date).Date;
            if (time is TimeSpan) return day + (TimeSpan)time;
            if (time is DateTime) return day + ((DateTime)time).TimeOfDay;

            TimeSpan parsed;
            return TimeSpan.TryParse(Convert.ToString(time), out parsed) ? day + parsed : (DateTime?)null;
        }

        /// <summary>"14:30 today", "06:00 tomorrow" or "06:00 on Tue 20 Oct".</summary>
        private static string DescribeDeparture(DateTime departs)
        {
            string time = departs.ToString("HH:mm", CultureInfo.InvariantCulture);
            if (departs.Date == DateTime.Today) return time + " today";
            if (departs.Date == DateTime.Today.AddDays(1)) return time + " tomorrow";
            return time + " on " + departs.ToString("ddd dd MMM", CultureInfo.CurrentCulture);
        }

        /// <summary>
        /// Describes the driver's currently running trip, or null when none is running.
        /// Excludes the trip being started so re-tapping Start is not reported as a clash.
        /// </summary>
        private string FindRunningTrip(int excludeScheduleId)
        {
            const string query = @"
                SELECT TOP (1) r.RouteName, s.DepartureTime
                FROM   Schedules s
                       INNER JOIN Routes r ON r.RouteID = s.RouteID
                WHERE  s.DriverID = @DriverID
                  AND  s.ScheduleID <> @ID
                  AND  ISNULL(s.Status,'Scheduled') = 'InProgress'";

            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.Add("@DriverID", SqlDbType.Int).Value = _driverId;
                cmd.Parameters.Add("@ID", SqlDbType.Int).Value = excludeScheduleId;
                con.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read()) return null;

                    return Convert.ToString(reader["RouteName"]) + " ("
                         + ((TimeSpan)reader["DepartureTime"]).ToString(@"hh\:mm") + ")";
                }
            }
        }

        // ------------------------------------------------------------------
        //  LOADING
        // ------------------------------------------------------------------

        /// <summary>
        /// Publishes the running trip to the banner and to the hidden field the
        /// position-sharing script reads. No running trip means the script does
        /// nothing at all - no permission prompt, no requests.
        /// </summary>
        private void LoadActiveTrip()
        {
            const string query = @"
                SELECT TOP (1) s.ScheduleID, r.RouteName, b.BusNumber, s.DepartureTime
                FROM   Schedules s
                       INNER JOIN Routes r ON r.RouteID = s.RouteID
                       INNER JOIN Buses  b ON b.BusID   = s.BusID
                WHERE  s.DriverID = @DriverID
                  AND  ISNULL(s.Status,'Scheduled') = 'InProgress'
                ORDER BY s.DepartureDate DESC, s.DepartureTime DESC";

            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.Add("@DriverID", SqlDbType.Int).Value = _driverId;
                con.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        pnlActiveTrip.Visible = false;
                        hfActiveScheduleID.Value = string.Empty;
                        return;
                    }

                    hfActiveScheduleID.Value = Convert.ToString(reader["ScheduleID"]);
                    litActiveTrip.Text = Server.HtmlEncode(
                        Convert.ToString(reader["RouteName"]) + " on bus "
                        + Convert.ToString(reader["BusNumber"]) + ", departed "
                        + ((TimeSpan)reader["DepartureTime"]).ToString(@"hh\:mm"));
                    pnlActiveTrip.Visible = true;
                }
            }
        }

        /// <summary>
        /// Chooses the trip the route map draws.
        ///
        /// A running trip wins, because that is the one the driver is on. Failing
        /// that, the next trip still to depart today - a driver about to pull off
        /// wants to see the route before they start it, not after. If neither
        /// exists there is nothing worth drawing, and the panel stays hidden rather
        /// than showing an empty map.
        ///
        /// This is deliberately NOT hfActiveScheduleID: that field gates position
        /// SENDING, which must happen only while a trip is genuinely in progress.
        /// Drawing a route the driver has not started yet is harmless; broadcasting
        /// a position for it is not.
        /// </summary>
        private void LoadMapTrip()
        {
            const string query = @"
                SELECT TOP (1)
                       s.ScheduleID, r.RouteName, b.BusNumber,
                       s.DepartureTime, ISNULL(s.Status,'Scheduled') AS Status,
                       (SELECT COUNT(*) FROM RouteStops rs WHERE rs.RouteID = r.RouteID) AS StopCount
                FROM   Schedules s
                       INNER JOIN Routes r ON r.RouteID = s.RouteID
                       INNER JOIN Buses  b ON b.BusID   = s.BusID
                WHERE  s.DriverID = @DriverID
                  AND  ISNULL(s.Status,'Scheduled') NOT IN ('Cancelled','Completed')
                  AND  s.DepartureDate = CAST(GETDATE() AS DATE)
                ORDER BY CASE WHEN ISNULL(s.Status,'Scheduled') = 'InProgress' THEN 0 ELSE 1 END,
                         s.DepartureTime";

            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.Add("@DriverID", SqlDbType.Int).Value = _driverId;
                con.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        pnlRouteMap.Visible = false;
                        hfMapScheduleID.Value = string.Empty;
                        return;
                    }

                    // A route with fewer than two stops has no line to draw. Rather
                    // than an empty grey box, the panel is hidden and the depot is
                    // told - in the audit trail sense - by the "Not mapped" badge on
                    // Manage Routes.
                    if (Convert.ToInt32(reader["StopCount"]) < 2)
                    {
                        pnlRouteMap.Visible = false;
                        hfMapScheduleID.Value = string.Empty;
                        return;
                    }

                    hfMapScheduleID.Value = Convert.ToString(reader["ScheduleID"]);

                    string status = Convert.ToString(reader["Status"]);
                    litMapTrip.Text = Server.HtmlEncode(
                        Convert.ToString(reader["RouteName"]) + " · "
                        + ((TimeSpan)reader["DepartureTime"]).ToString(@"hh\:mm") + " · "
                        + (status == "InProgress" ? "on the road" : "not started"));

                    pnlRouteMap.Visible = true;
                }
            }
        }

        private void LoadSchedule(string filter)
        {
            string query = @"
                SELECT s.ScheduleID,
                       r.RouteName,
                       b.BusNumber,
                       s.DepartureDate,
                       s.DepartureTime,
                       s.ArrivalTime,
                       ISNULL(s.Status,'Scheduled') AS Status
                FROM   Schedules s
                       INNER JOIN Routes r ON r.RouteID = s.RouteID
                       INNER JOIN Buses  b ON b.BusID   = s.BusID
                WHERE  s.DriverID = @DriverID";

            switch (filter)
            {
                case "TODAY":
                    query += " AND s.DepartureDate = CAST(GETDATE() AS DATE)";
                    break;
                case "UPCOMING":
                    query += " AND s.DepartureDate > CAST(GETDATE() AS DATE)";
                    break;
                case "COMPLETED":
                    query += " AND ISNULL(s.Status,'Scheduled') = 'Completed'";
                    break;
            }

            query += " ORDER BY s.DepartureDate, s.DepartureTime";

            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.Add("@DriverID", SqlDbType.Int).Value = _driverId;

                using (var adapter = new SqlDataAdapter(cmd))
                {
                    var table = new DataTable();
                    adapter.Fill(table);
                    gvMySchedule.DataSource = table;
                    gvMySchedule.DataBind();
                }
            }
        }

        private void ShowMessage(string message)
        {
            lblMessage.Text = message;
            lblMessage.Visible = !string.IsNullOrEmpty(message);
        }

        // ------------------------------------------------------------------
        // PRESENTATION HELPERS
        // Called from the .aspx data-binding expressions, so they must be
        // protected (or public) rather than private.
        // ------------------------------------------------------------------

        /// <summary>SQL TIME arrives as a TimeSpan; render it as 24-hour clock time.</summary>
        protected string FormatTime(object value)
        {
            if (value == null || value == DBNull.Value) return "Open-ended";
            if (value is TimeSpan) return ((TimeSpan)value).ToString(@"hh\:mm");
            if (value is DateTime) return ((DateTime)value).ToString("HH:mm");
            return Convert.ToString(value);
        }

        /// <summary>True once the trip's departure time has been reached (Start trip is offered).</summary>
        protected bool CanStart(object date, object time)
        {
            DateTime? departs = Combine(date, time);
            return !departs.HasValue || departs.Value.AddMinutes(-EarlyStartMinutes) <= DateTime.Now;
        }

        /// <summary>The label shown instead of Start trip before departure.</summary>
        protected string OpensAtText(object date, object time)
        {
            DateTime? departs = Combine(date, time);
            if (!departs.HasValue) return string.Empty;
            return Server.HtmlEncode("Start opens " + DescribeDeparture(departs.Value.AddMinutes(-EarlyStartMinutes)));
        }

        /// <summary>The opening time for the page's self-reload script (local time, ISO 8601).</summary>
        protected string OpensAtIso(object date, object time)
        {
            DateTime? departs = Combine(date, time);
            return departs.HasValue
                ? departs.Value.AddMinutes(-EarlyStartMinutes).ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture)
                : string.Empty;
        }

        /// <summary>Maps a schedule status onto one of the theme's badge colours.</summary>
        protected string StatusBadgeClass(object status)
        {
            string s = Convert.ToString(status);
            if (string.IsNullOrEmpty(s)) return "badge-grey";

            switch (s.Trim().ToLowerInvariant())
            {
                case "completed":  return "badge-success";
                case "cancelled":  return "badge-danger";
                case "inprogress": return "badge-warning";
                case "delayed":    return "badge-warning";
                default:           return "badge-teal";   // Scheduled and anything new
            }
        }

    }
}
