using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web.UI;
using System.Web.UI.WebControls;
using ForteBusDepot.Web;
using ForteBusDepot.Core.Scheduling;

namespace ForteBusDepot.Web.MasterPages
{
    /// <summary>
    /// UC5 - Assign Schedules.
    ///
    /// CHANGE SPECIFICATION v1.0, item 1.6 - SCHEDULE CLASH DETECTION
    /// -------------------------------------------------------------
    /// Before any INSERT or UPDATE the page must satisfy all of:
    ///   1. Bus, driver and route selected; departure date and time supplied.
    ///   2. Departure date is not in the past.
    ///   3. Arrival time (when supplied) is later than departure time.
    ///   4. No non-cancelled schedule on the SAME DepartureDate uses the same BusID or
    ///      DriverID with an overlapping window.
    ///
    /// The overlap test is the standard half-open interval rule:
    ///
    ///         newStart &lt; existingEnd  AND  newEnd &gt; existingStart
    ///
    /// A NULL ArrivalTime is treated as end-of-day (23:59:59), so an open-ended trip
    /// blocks everything after its departure - the safe reading. The record being
    /// edited is excluded so re-saving an existing trip never conflicts with itself,
    /// and Cancelled rows are ignored so the UC5 cancel alternate flow frees the slot.
    ///
    ///
    /// CHANGE SPECIFICATION v2.0 ADDENDUM A, section A1 - PREVENT, DON'T VALIDATE
    /// -------------------------------------------------------------------------
    /// Sprint 1 caught a clash on save and explained it. That is a good error message,
    /// but the better screen never offers the clashing choice at all (heuristic 5,
    /// error prevention). So, in Sprint 2:
    ///
    ///   * The form asks for the ROUTE and the WINDOW first. Once departure date and
    ///     time are known, the bus and driver lists are re-queried with a NOT EXISTS
    ///     filter and show only vehicles and drivers actually free in that window.
    ///   * The departure date defaults to today - nobody types today's date.
    ///   * The arrival time is estimated from the route's distance and average speed
    ///     and filled in automatically when it is blank. It stays editable.
    ///   * The status dropdown is hidden while creating: a new trip is always
    ///     'Scheduled', so there is nothing to choose (spec 4.4).
    ///
    /// The Sprint 1 clash check is DELIBERATELY KEPT as a server-side backstop. The
    /// filtered lists are a UI affordance; two administrators saving at the same
    /// moment, or a stale page posted after another booking landed, still have to be
    /// caught at the point of writing. Prevention and validation are not alternatives.
    ///
    /// Prerequisite: 02_Sprint2_Schema.sql (adds Routes.AverageSpeedKph). Until it is
    /// run the arrival estimate falls back to a default speed rather than failing.
    ///
    ///
    /// OPERATIONS PASS (October 2026) - REPEAT SCHEDULES
    /// -------------------------------------------------
    /// A trip that runs every weekday used to be assigned twenty times by hand. A new
    /// trip can now repeat - every day, on weekdays, or weekly on the same day - up to
    /// a "repeat until" date no more than MaxRepeatDays ahead. Every date in the series
    /// goes through the SAME clash check as a single trip (FindConflict), inside one
    /// transaction: a date on which the bus or driver is already booked is skipped and
    /// listed, never double-booked. Each date becomes its own Schedules row, so a single
    /// day can still be edited or cancelled on its own, and the driver, ticketing and
    /// reporting screens need no change. Repeat is offered only when creating.
    /// </summary>
    public partial class AssignSchedules : System.Web.UI.Page
    {
        private static readonly TimeSpan EndOfDay = new TimeSpan(23, 59, 59);

        /// <summary>Used for the arrival estimate when a route has no AverageSpeedKph.</summary>
        private const decimal FallbackAverageSpeedKph = 45m;

        /// <summary>The furthest a repeating trip may run past its first date.</summary>
        private const int MaxRepeatDays = ScheduleRules.MaxRepeatDays;

        /// <summary>Repeat-until date suggested when a repeat is first chosen: four weeks.</summary>
        private const int DefaultRepeatDays = 27;

        private const string RepeatOnce = "ONCE";
        private const string RepeatDaily = "DAILY";
        private const string RepeatWeekdays = "WEEKDAYS";
        private const string RepeatWeekly = "WEEKLY";

        private string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack) return;

            try
            {
                LoadRoutes();

                // Addendum A section A1 - the system knows what day it is.
                txtDepartureDate.Text = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

                LoadAllBuses();
                LoadAllDrivers();
                ShowSlotHint("Pick a route and a departure time - the bus and driver lists will then "
                             + "show only what is free in that window.", false);

                LoadSchedules();
                LoadStats();
            }
            catch (SqlException)
            {
                ShowMessage("Schedule data could not be loaded. Check the database connection.", "error");
            }
        }

        // ==================================================================
        //  ADDENDUM A section A1 - DERIVED FIELDS AND FILTERED LISTS
        // ==================================================================

        /// <summary>Route changed: re-estimate the arrival time, then re-filter availability.</summary>
        protected void ddlRoute_SelectedIndexChanged(object sender, EventArgs e)
        {
            try
            {
                ApplyArrivalEstimate();
                RefreshAvailability();
            }
            catch (SqlException)
            {
                ShowMessage("Availability could not be checked. Check the database connection.", "error");
            }
        }

        /// <summary>Departure date, departure time or arrival time changed.</summary>
        protected void Slot_Changed(object sender, EventArgs e)
        {
            try
            {
                if (ReferenceEquals(sender, txtArrivalTime))
                {
                    // The user edited the arrival box themselves - including clearing it to
                    // leave the trip open-ended. From here on it is theirs, not ours, so we
                    // stop estimating into it.
                    hfArrivalAuto.Value = string.Empty;
                    lblArrivalHint.Text = string.Empty;
                }
                else
                {
                    ApplyArrivalEstimate();
                }

                RefreshAvailability();
                RefreshRepeatHint();
            }
            catch (SqlException)
            {
                ShowMessage("Availability could not be checked. Check the database connection.", "error");
            }
        }

        /// <summary>
        /// Fills the arrival time from route distance and average speed, but ONLY when the
        /// field is empty. An arrival time the user typed is never overwritten - silently
        /// changing something a person entered is worse than leaving a stale estimate.
        /// </summary>
        private void ApplyArrivalEstimate()
        {
            int routeId;
            TimeSpan departure;

            bool haveRoute = int.TryParse(ddlRoute.SelectedValue, out routeId) && routeId > 0;
            bool haveDeparture = TimeSpan.TryParse(txtDepartureTime.Text.Trim(), out departure);

            if (!haveRoute || !haveDeparture)
            {
                lblArrivalHint.Text = string.Empty;
                return;
            }

            bool arrivalIsOurs = hfArrivalAuto.Value == "1";

            if (!string.IsNullOrWhiteSpace(txtArrivalTime.Text) && !arrivalIsOurs)
            {
                // A time the user typed is never overwritten - silently changing something
                // a person entered is worse than leaving it alone.
                lblArrivalHint.Text = string.Empty;
                return;
            }

            int minutes;
            if (!TryGetRouteTravelMinutes(routeId, out minutes))
            {
                hfArrivalAuto.Value = string.Empty;
                lblArrivalHint.CssClass = "form-hint";
                lblArrivalHint.Text = "This route has no distance recorded, so the arrival time "
                                    + "cannot be estimated. Add a distance in Manage Routes, or type "
                                    + "the arrival time here.";
                return;
            }

            TimeSpan arrival = departure.Add(TimeSpan.FromMinutes(minutes));

            if (arrival >= TimeSpan.FromDays(1))
            {
                // The trip would run past midnight. The schema stores a TIME, so an
                // overnight arrival cannot be represented - say so rather than wrapping
                // silently to a time that reads as EARLIER than departure.
                lblArrivalHint.CssClass = "form-hint";
                lblArrivalHint.Text = string.Format(CultureInfo.CurrentCulture,
                    "This route takes about {0} and would arrive after midnight, which this "
                    + "schedule cannot store. Choose an earlier departure or split the trip.",
                    DescribeDuration(minutes));
                txtArrivalTime.Text = string.Empty;
                hfArrivalAuto.Value = string.Empty;
                return;
            }

            txtArrivalTime.Text = arrival.ToString(@"hh\:mm");
            hfArrivalAuto.Value = "1";     // ours, so a later route/time change may update it
            lblArrivalHint.CssClass = "form-hint hint-live";
            lblArrivalHint.Text = string.Format(CultureInfo.CurrentCulture,
                "Estimated at {0} from the route distance. Type over it if you need to - "
                + "once you do, it stays as you set it.",
                DescribeDuration(minutes));
        }

        private static string DescribeDuration(int minutes)
        {
            if (minutes < 60) return minutes + " min";
            int hours = minutes / 60;
            int rest = minutes % 60;
            return rest == 0
                ? hours + (hours == 1 ? " hour" : " hours")
                : hours + "h " + rest + "m";
        }

        /// <summary>
        /// Journey time in minutes, rounded up to the next 5. False when the route has no
        /// usable distance.
        /// </summary>
        private bool TryGetRouteTravelMinutes(int routeId, out int minutes)
        {
            minutes = 0;

            decimal distance = 0m;
            decimal speed = FallbackAverageSpeedKph;

            using (var con = new SqlConnection(ConnectionString))
            {
                con.Open();

                using (var cmd = new SqlCommand("SELECT DistanceKM FROM Routes WHERE RouteID = @ID", con))
                {
                    cmd.Parameters.Add("@ID", SqlDbType.Int).Value = routeId;
                    object value = cmd.ExecuteScalar();
                    if (value == null || value == DBNull.Value) return false;
                    distance = Convert.ToDecimal(value, CultureInfo.InvariantCulture);
                }

                // AverageSpeedKph arrives with 02_Sprint2_Schema.sql. If that script has not
                // been run yet the column does not exist and this SELECT throws - fall back
                // to the default speed instead of taking the page down.
                try
                {
                    using (var cmd = new SqlCommand("SELECT AverageSpeedKph FROM Routes WHERE RouteID = @ID", con))
                    {
                        cmd.Parameters.Add("@ID", SqlDbType.Int).Value = routeId;
                        object value = cmd.ExecuteScalar();
                        if (value != null && value != DBNull.Value)
                        {
                            decimal fromDatabase = Convert.ToDecimal(value, CultureInfo.InvariantCulture);
                            if (fromDatabase > 0m) speed = fromDatabase;
                        }
                    }
                }
                catch (SqlException)
                {
                    // Column not present yet - the fallback speed stands.
                }
            }

            if (distance <= 0m || speed <= 0m) return false;

            double rawMinutes = (double)(distance / speed) * 60.0;
            minutes = (int)(Math.Ceiling(rawMinutes / 5.0) * 5);
            if (minutes <= 0) minutes = 5;
            return true;
        }

        /// <summary>
        /// Re-binds the bus and driver lists to only those free in the selected window.
        /// If the window is not yet known, both lists show everything and the hint says so.
        /// </summary>
        private void RefreshAvailability()
        {
            string previousBus = ddlBus.SelectedValue;
            string previousDriver = ddlDriver.SelectedValue;

            DateTime date;
            TimeSpan start, end;

            if (!TryReadSlot(out date, out start, out end))
            {
                LoadAllBuses();
                LoadAllDrivers();
                Reselect(ddlBus, previousBus);
                Reselect(ddlDriver, previousDriver);
                ShowSlotHint("Pick a route and a departure time - the bus and driver lists will then "
                             + "show only what is free in that window.", false);
                return;
            }

            int? editingId = EditingScheduleId();

            LoadAvailableBuses(date, start, end, editingId);
            LoadAvailableDrivers(date, start, end, editingId);

            bool busStillFree = Reselect(ddlBus, previousBus);
            bool driverStillFree = Reselect(ddlDriver, previousDriver);

            // Items.Count - 1 excludes the "Select ..." prompt row.
            int freeBuses = ddlBus.Items.Count - 1;
            int freeDrivers = ddlDriver.Items.Count - 1;

            string window = start.ToString(@"hh\:mm") + " - " + end.ToString(@"hh\:mm");

            if (freeBuses == 0 || freeDrivers == 0)
            {
                ShowSlotHint(string.Format(CultureInfo.CurrentCulture,
                    "Nothing is free on {0} between {1}. Every {2} is already on a trip that "
                    + "overlaps this window. Try a different time, or cancel one of those trips first.",
                    date.ToString("dd MMM yyyy"), window,
                    freeBuses == 0 && freeDrivers == 0 ? "bus and driver"
                        : freeBuses == 0 ? "bus" : "driver"), false);
                return;
            }

            ShowSlotHint(string.Format(CultureInfo.CurrentCulture,
                "{0} bus{1} and {2} driver{3} free on {4} between {5}. Anything already on an "
                + "overlapping trip is not listed.",
                freeBuses, freeBuses == 1 ? "" : "es",
                freeDrivers, freeDrivers == 1 ? "" : "s",
                date.ToString("dd MMM yyyy"), window), true);

            if (!busStillFree || !driverStillFree)
            {
                ShowMessage(!busStillFree && !driverStillFree
                        ? "The bus and driver you had chosen are not free in this window, so both selections were cleared."
                        : !busStillFree
                            ? "The bus you had chosen is not free in this window, so that selection was cleared."
                            : "The driver you had chosen is not free in this window, so that selection was cleared.",
                    "warn");
            }
        }

        /// <summary>
        /// Reads the departure window from the form. False when it is not yet complete or
        /// not yet valid - this is a "can we filter?" question, not validation, so it shows
        /// no messages. btnSave_Click does the real validation.
        /// </summary>
        private bool TryReadSlot(out DateTime date, out TimeSpan start, out TimeSpan end)
        {
            date = DateTime.MinValue;
            start = end = TimeSpan.Zero;

            if (!DateTime.TryParse(txtDepartureDate.Text.Trim(), CultureInfo.CurrentCulture,
                                   DateTimeStyles.None, out date))
                return false;

            if (!TimeSpan.TryParse(txtDepartureTime.Text.Trim(), out start))
                return false;

            string arrivalText = txtArrivalTime.Text.Trim();
            if (string.IsNullOrWhiteSpace(arrivalText))
            {
                end = EndOfDay;          // open-ended trip blocks the rest of the day
                return true;
            }

            if (!TimeSpan.TryParse(arrivalText, out end)) return false;
            if (end <= start) return false;

            return true;
        }

        private int? EditingScheduleId()
        {
            int parsed;
            if (!string.IsNullOrWhiteSpace(hfScheduleID.Value) && int.TryParse(hfScheduleID.Value, out parsed))
                return parsed;
            return null;
        }

        /// <summary>
        /// Restores a previously chosen value after a re-bind. Returns false when that value
        /// is no longer in the list - i.e. it stopped being available.
        /// </summary>
        private static bool Reselect(DropDownList list, string value)
        {
            if (string.IsNullOrEmpty(value)) return true;

            ListItem item = list.Items.FindByValue(value);
            if (item == null) return false;

            list.ClearSelection();
            item.Selected = true;
            return true;
        }

        private void ShowSlotHint(string text, bool positive)
        {
            lblSlotHint.CssClass = positive ? "form-hint hint-live" : "form-hint";
            lblSlotHint.Text = text;
        }

        // ==================================================================
        //  OPERATIONS PASS - REPEAT SCHEDULES
        // ==================================================================

        /// <summary>Repeat pattern or repeat-until date changed.</summary>
        protected void Repeat_Changed(object sender, EventArgs e)
        {
            bool repeating = ddlRepeat.SelectedValue != RepeatOnce;
            pnlRepeatUntil.Visible = repeating;

            DateTime first;
            if (repeating && string.IsNullOrWhiteSpace(txtRepeatUntil.Text) &&
                DateTime.TryParse(txtDepartureDate.Text.Trim(), CultureInfo.CurrentCulture, DateTimeStyles.None, out first))
            {
                // The system suggests four weeks rather than leaving the box empty.
                txtRepeatUntil.Text = first.AddDays(DefaultRepeatDays)
                                           .ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            }

            RefreshRepeatHint();
        }

        /// <summary>Says how many trips the current repeat settings would create.</summary>
        private void RefreshRepeatHint()
        {
            lblRepeatHint.CssClass = "form-hint";

            if (ddlRepeat.SelectedValue == RepeatOnce || EditingScheduleId().HasValue)
            {
                lblRepeatHint.Text = string.Empty;
                return;
            }

            List<DateTime> dates;
            string problem;
            if (!TryBuildRepeatDates(out dates, out problem))
            {
                lblRepeatHint.Text = problem;
                return;
            }

            lblRepeatHint.CssClass = "form-hint hint-live";
            lblRepeatHint.Text = string.Format(CultureInfo.CurrentCulture,
                "Creates {0} trip{1}, {2} to {3}. The bus and driver lists are checked for the "
                + "first date; any later date on which they are already booked is skipped and listed.",
                dates.Count, dates.Count == 1 ? "" : "s",
                dates[0].ToString("ddd dd MMM", CultureInfo.CurrentCulture),
                dates[dates.Count - 1].ToString("ddd dd MMM yyyy", CultureInfo.CurrentCulture));
        }

        /// <summary>
        /// The dates the repeat settings produce, starting at the departure date. False,
        /// with the reason, when the settings are incomplete or out of range.
        /// </summary>
        private bool TryBuildRepeatDates(out List<DateTime> dates, out string problem)
        {
            dates = new List<DateTime>();
            problem = null;

            DateTime first;
            if (!DateTime.TryParse(txtDepartureDate.Text.Trim(), CultureInfo.CurrentCulture, DateTimeStyles.None, out first))
            {
                problem = "Choose the first departure date, then the repeat.";
                return false;
            }
            first = first.Date;

            RepeatPattern pattern;
            switch (ddlRepeat.SelectedValue)
            {
                case RepeatDaily:    pattern = RepeatPattern.Daily; break;
                case RepeatWeekdays: pattern = RepeatPattern.Weekdays; break;
                case RepeatWeekly:   pattern = RepeatPattern.Weekly; break;
                default:             pattern = RepeatPattern.Once; break;
            }

            DateTime until;
            DateTime? repeatUntil = DateTime.TryParse(txtRepeatUntil.Text.Trim(), CultureInfo.CurrentCulture, DateTimeStyles.None, out until)
                ? until : (DateTime?)null;

            // The rule itself is in ForteBusDepot.Core (ScheduleRules), where it is unit tested.
            return ScheduleRules.TryBuildRepeatDates(first, repeatUntil, pattern, out dates, out problem);
        }

        /// <summary>
        /// Creates one trip per date in a single transaction. Each date is checked with
        /// the same clash rule as a single save; a clashing date is skipped, not written.
        /// </summary>
        private void SaveSeries(int busId, int driverId, int routeId, List<DateTime> dates,
                                TimeSpan departureTime, TimeSpan? arrivalTime)
        {
            TimeSpan newEnd = arrivalTime ?? EndOfDay;
            var created = new List<DateTime>();
            var skipped = new List<string>();

            using (var con = new SqlConnection(ConnectionString))
            {
                con.Open();
                using (SqlTransaction tx = con.BeginTransaction(IsolationLevel.Serializable))
                {
                    foreach (DateTime date in dates)
                    {
                        Conflict clash = ReadConflict(busId, driverId, date, departureTime, newEnd, null, con, tx);
                        if (clash != null)
                        {
                            skipped.Add(date.ToString("ddd dd MMM", CultureInfo.CurrentCulture) + " (" + clash.Short() + ")");
                            continue;
                        }

                        Save(busId, driverId, routeId, date, departureTime, arrivalTime, null, con, tx);
                        created.Add(date);
                    }

                    tx.Commit();
                }
            }

            if (created.Count == 0)
            {
                ShowMessage("No trips were created. The bus or driver is already booked on every date: "
                            + string.Join("; ", skipped) + ".", "error");
                RefreshAvailability();
                return;
            }

            AuditLog.Write(string.Format(CultureInfo.InvariantCulture,
                "Created repeating schedule ({0}): {1} trips {2:yyyy-MM-dd} to {3:yyyy-MM-dd} at {4:hh\\:mm}",
                ddlRepeat.SelectedItem.Text, created.Count, created[0], created[created.Count - 1], departureTime));

            string message = string.Format(CultureInfo.CurrentCulture,
                "{0} trip{1} assigned, {2} to {3}.",
                created.Count, created.Count == 1 ? "" : "s",
                created[0].ToString("ddd dd MMM", CultureInfo.CurrentCulture),
                created[created.Count - 1].ToString("ddd dd MMM yyyy", CultureInfo.CurrentCulture));

            if (skipped.Count > 0)
                message += " Skipped " + skipped.Count + " date" + (skipped.Count == 1 ? "" : "s")
                         + " where the bus or driver was already booked: " + string.Join("; ", skipped) + ".";

            ShowMessage(message, skipped.Count > 0 ? "warn" : "success");

            ClearForm();
            LoadSchedules();
            LoadStats();
        }

        // ==================================================================
        //  DROPDOWN AND GRID LOADERS
        // ==================================================================

        /// <summary>
        /// The half-open overlap rule, expressed as a NOT EXISTS filter. This is the same
        /// test as FindConflict below - deliberately so: the list a user can pick from and
        /// the check that guards the write must never disagree.
        /// </summary>
        private const string OverlapFilter = @"
                    AND  s.DepartureDate = @DepartureDate
                    AND  ISNULL(s.Status,'Scheduled') <> 'Cancelled'
                    AND  (@ExcludeID IS NULL OR s.ScheduleID <> @ExcludeID)
                    AND  @NewStart < ISNULL(s.ArrivalTime, @EndOfDay)
                    AND  @NewEnd   > s.DepartureTime";

        private void LoadAllBuses()
        {
            // Retired buses are excluded - spec 1.7 soft-deletes rather than removing rows,
            // so a retired bus must not remain assignable.
            BindList(ddlBus,
                "SELECT BusID, BusNumber FROM Buses WHERE ISNULL(Status,'Active') <> 'Retired' ORDER BY BusNumber",
                "BusNumber", "BusID", "Select bus");
        }

        private void LoadAllDrivers()
        {
            BindList(ddlDriver, @"
                SELECT d.DriverID, u.FullName
                FROM   Drivers d
                       INNER JOIN Users u ON d.UserID = u.UserID
                WHERE  ISNULL(d.Status,'Available') <> 'Retired'
                ORDER BY u.FullName", "FullName", "DriverID", "Select driver");
        }

        private void LoadAvailableBuses(DateTime date, TimeSpan start, TimeSpan end, int? excludeScheduleId)
        {
            string query = @"
                SELECT b.BusID, b.BusNumber
                FROM   Buses b
                WHERE  ISNULL(b.Status,'Active') <> 'Retired'
                  AND  NOT EXISTS (
                        SELECT 1
                        FROM   Schedules s
                        WHERE  s.BusID = b.BusID" + OverlapFilter + @")
                ORDER BY b.BusNumber";

            BindList(ddlBus, query, "BusNumber", "BusID", "Select bus",
                cmd => AddSlotParameters(cmd, date, start, end, excludeScheduleId));
        }

        private void LoadAvailableDrivers(DateTime date, TimeSpan start, TimeSpan end, int? excludeScheduleId)
        {
            string query = @"
                SELECT d.DriverID, u.FullName
                FROM   Drivers d
                       INNER JOIN Users u ON d.UserID = u.UserID
                WHERE  ISNULL(d.Status,'Available') <> 'Retired'
                  AND  NOT EXISTS (
                        SELECT 1
                        FROM   Schedules s
                        WHERE  s.DriverID = d.DriverID" + OverlapFilter + @")
                ORDER BY u.FullName";

            BindList(ddlDriver, query, "FullName", "DriverID", "Select driver",
                cmd => AddSlotParameters(cmd, date, start, end, excludeScheduleId));
        }

        private void AddSlotParameters(SqlCommand cmd, DateTime date, TimeSpan start,
                                       TimeSpan end, int? excludeScheduleId)
        {
            cmd.Parameters.Add("@DepartureDate", SqlDbType.Date).Value = date.Date;
            cmd.Parameters.Add("@NewStart", SqlDbType.Time).Value = start;
            cmd.Parameters.Add("@NewEnd", SqlDbType.Time).Value = end;
            cmd.Parameters.Add("@EndOfDay", SqlDbType.Time).Value = EndOfDay;
            cmd.Parameters.Add("@ExcludeID", SqlDbType.Int).Value =
                excludeScheduleId.HasValue ? (object)excludeScheduleId.Value : DBNull.Value;
        }

        private void LoadRoutes()
        {
            BindList(ddlRoute,
                "SELECT RouteID, RouteName FROM Routes WHERE ISNULL(IsActive,1) = 1 ORDER BY RouteName",
                "RouteName", "RouteID", "Select route");
        }

        private void BindList(DropDownList list, string query, string textField, string valueField,
                              string prompt, Action<SqlCommand> addParameters = null)
        {
            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(query, con))
            {
                if (addParameters != null) addParameters(cmd);

                using (var adapter = new SqlDataAdapter(cmd))
                {
                    var table = new DataTable();
                    adapter.Fill(table);

                    list.DataSource = table;
                    list.DataTextField = textField;
                    list.DataValueField = valueField;
                    list.DataBind();
                    list.Items.Insert(0, new ListItem(prompt, string.Empty));
                }
            }
        }

        /// <summary>
        /// True while the list is showing rows that have been cleared. Held in
        /// ViewState rather than Session so two administrators on two machines do not
        /// change each other's view, and so it resets when the page is left.
        /// </summary>
        private bool ShowCleared
        {
            get { return ViewState["ShowCleared"] != null && (bool)ViewState["ShowCleared"]; }
            set { ViewState["ShowCleared"] = value; }
        }

        private void LoadSchedules()
        {
            // HiddenAt IS NULL is the whole filter: a cleared row is still a row, it is
            // just off the working list. @ShowCleared = 1 lifts the filter.
            const string query = @"
                SELECT s.ScheduleID, b.BusNumber, u.FullName AS DriverName, r.RouteName,
                       s.DepartureDate, s.DepartureTime, s.ArrivalTime, s.Status, s.HiddenAt
                FROM   Schedules s
                       INNER JOIN Buses   b ON s.BusID    = b.BusID
                       INNER JOIN Drivers d ON s.DriverID = d.DriverID
                       INNER JOIN Users   u ON d.UserID   = u.UserID
                       INNER JOIN Routes  r ON s.RouteID  = r.RouteID
                WHERE  (@ShowCleared = 1 OR s.HiddenAt IS NULL)
                ORDER BY s.DepartureDate DESC, s.DepartureTime DESC";

            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.Add("@ShowCleared", SqlDbType.Bit).Value = ShowCleared;

                using (var adapter = new SqlDataAdapter(cmd))
                {
                    var table = new DataTable();
                    adapter.Fill(table);
                    gvSchedules.DataSource = table;
                    gvSchedules.DataBind();
                }
            }

            UpdateClearedNote();
        }

        /// <summary>
        /// Says how many rows are off the list, so a shrinking table is never a mystery.
        /// Without this, clearing rows looks indistinguishable from losing them.
        /// </summary>
        private void UpdateClearedNote()
        {
            int cleared;
            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand("SELECT COUNT(*) FROM Schedules WHERE HiddenAt IS NOT NULL", con))
            {
                con.Open();
                cleared = Convert.ToInt32(cmd.ExecuteScalar());
            }

            btnToggleCleared.Text = ShowCleared ? "Hide cleared" : "Show cleared";
            btnClearAllSchedules.Visible = !ShowCleared;

            if (cleared == 0)
            {
                lblClearedNote.Text = "Nothing has been cleared. Finished trips can be cleared "
                                    + "from the list without being deleted.";
                btnToggleCleared.Visible = false;
                return;
            }

            btnToggleCleared.Visible = true;
            lblClearedNote.Text = ShowCleared
                ? "Showing <strong>all " + cleared + " cleared</strong> row(s) as well. They are still in the database."
                : "<strong>" + cleared + "</strong> cleared row(s) are hidden from this list. Nothing was deleted.";
        }

        private void LoadStats()
        {
            const string query = @"
                SELECT COUNT(*)                                                   AS Total,
                       -- A trip the driver has started is still on the schedule, so it
                       -- counts here. Without this the four tiles would no longer add up
                       -- to Total once 'InProgress' entered the vocabulary.
                       SUM(CASE WHEN Status IN ('Scheduled','InProgress') THEN 1 ELSE 0 END) AS Scheduled,
                       SUM(CASE WHEN Status = 'Completed' THEN 1 ELSE 0 END)      AS Completed,
                       SUM(CASE WHEN Status = 'Cancelled' THEN 1 ELSE 0 END)      AS Cancelled
                FROM   Schedules";

            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(query, con))
            {
                con.Open();
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read()) return;
                    lblTotal.Text     = ReadCount(reader, "Total");
                    lblScheduled.Text = ReadCount(reader, "Scheduled");
                    lblCompleted.Text = ReadCount(reader, "Completed");
                    lblCancelled.Text = ReadCount(reader, "Cancelled");
                }
            }
        }

        private static string ReadCount(SqlDataReader reader, string column)
        {
            object value = reader[column];
            return value == DBNull.Value ? "0" : Convert.ToInt32(value).ToString(CultureInfo.InvariantCulture);
        }

        // ==================================================================
        //  SAVE - validation, clash detection, then write
        // ==================================================================

        protected void btnSave_Click(object sender, EventArgs e)
        {
            // Spec 1.5 - code-behind checks IsValid even where ASP.NET validators exist.
            Page.Validate();
            if (!Page.IsValid) { ShowMessage("Please correct the highlighted fields.", "error"); return; }

            int busId, driverId, routeId;
            DateTime departureDate;
            TimeSpan departureTime, arrivalTime;
            bool hasArrival;

            // ---------- STEP 1: field-level validation ----------
            if (!TryReadForm(out busId, out driverId, out routeId,
                             out departureDate, out departureTime,
                             out arrivalTime, out hasArrival))
            {
                return;   // TryReadForm has already shown the reason
            }

            // ---------- STEP 2: clash detection ----------
            // Addendum A section A1: the dropdowns already exclude anything busy, so this
            // should never fire from normal use. It stays because "should never" is not
            // "cannot" - a second administrator may have booked the slot while this page
            // was open, and the filtered list is only as fresh as the last postback.
            int? editingId = EditingScheduleId();

            TimeSpan newEnd = hasArrival ? arrivalTime : EndOfDay;

            // ---------- Operations pass: a repeating NEW trip ----------
            if (!editingId.HasValue && ddlRepeat.SelectedValue != RepeatOnce)
            {
                List<DateTime> dates;
                string problem;
                if (!TryBuildRepeatDates(out dates, out problem))
                {
                    ShowMessage(problem, "error");
                    return;
                }

                try
                {
                    SaveSeries(busId, driverId, routeId, dates, departureTime,
                               hasArrival ? (TimeSpan?)arrivalTime : null);
                }
                catch (SqlException)
                {
                    ShowMessage("The repeating schedule could not be saved. Nothing was written - please try again.", "error");
                }
                return;
            }

            try
            {
                string conflict = FindConflict(busId, driverId, departureDate, departureTime, newEnd, editingId);
                if (conflict != null)
                {
                    ShowMessage(conflict, "error");
                    RefreshAvailability();   // re-filter so the taken option disappears
                    return;                  // nothing is written
                }

                // ---------- STEP 3: write ----------
                Save(busId, driverId, routeId, departureDate, departureTime,
                     hasArrival ? (TimeSpan?)arrivalTime : null, editingId);

                ShowMessage(editingId.HasValue
                    ? "Schedule updated successfully."
                    : "Schedule assigned successfully.", "success");

                AuditLog.Write((editingId.HasValue ? "Updated" : "Created") +
                               " schedule for " + departureDate.ToString("yyyy-MM-dd") +
                               " " + departureTime.ToString(@"hh\:mm"));

                ClearForm();
                LoadSchedules();
                LoadStats();
            }
            catch (SqlException)
            {
                ShowMessage("The schedule could not be saved. Please try again.", "error");
            }
            catch (Exception)
            {
                ShowMessage("Something went wrong while saving the schedule.", "error");
            }
        }

        /// <summary>
        /// Reads and validates every form field. Returns false and shows a message on the
        /// first problem, so the user is never told about a later field before an earlier one.
        /// </summary>
        private bool TryReadForm(out int busId, out int driverId, out int routeId,
                                 out DateTime departureDate, out TimeSpan departureTime,
                                 out TimeSpan arrivalTime, out bool hasArrival)
        {
            busId = driverId = routeId = 0;
            departureDate = DateTime.MinValue;
            departureTime = arrivalTime = TimeSpan.Zero;
            hasArrival = false;

            // Field order matches the form order, so the first complaint is about the
            // first thing the user would have filled in.
            if (!int.TryParse(ddlRoute.SelectedValue, out routeId) || routeId <= 0)
            { ShowMessage("Select a route.", "error"); return false; }

            if (!DateTime.TryParse(txtDepartureDate.Text.Trim(), CultureInfo.CurrentCulture,
                                   DateTimeStyles.None, out departureDate))
            { ShowMessage("Enter a valid departure date (yyyy-mm-dd).", "error"); return false; }

            if (!TimeSpan.TryParse(txtDepartureTime.Text.Trim(), out departureTime))
            { ShowMessage("Enter a valid departure time (hh:mm).", "error"); return false; }

            string arrivalText = txtArrivalTime.Text.Trim();
            if (!string.IsNullOrWhiteSpace(arrivalText))
            {
                if (!TimeSpan.TryParse(arrivalText, out arrivalTime))
                { ShowMessage("Enter a valid arrival time (hh:mm).", "error"); return false; }

                hasArrival = true;
            }

            // Range, arrival-after-departure and "not in the past" (date AND time: the
            // old check only compared dates, so a trip could be booked for 06:00 at 10:00).
            string slotProblem = ScheduleRules.ValidateSlot(departureDate, departureTime,
                                                            hasArrival ? arrivalTime : (TimeSpan?)null, DateTime.Now);
            if (slotProblem != null) { ShowMessage(slotProblem, "error"); return false; }

            if (!int.TryParse(ddlBus.SelectedValue, out busId) || busId <= 0)
            { ShowMessage("Select a bus. Only buses free in this window are listed.", "error"); return false; }

            if (!int.TryParse(ddlDriver.SelectedValue, out driverId) || driverId <= 0)
            { ShowMessage("Select a driver. Only drivers free in this window are listed.", "error"); return false; }

            return true;
        }

        /// <summary>
        /// Returns a human-readable description of the first clashing trip, or null when
        /// the slot is free. Overlap rule: newStart &lt; existingEnd AND newEnd &gt; existingStart.
        /// </summary>
        private string FindConflict(int busId, int driverId, DateTime departureDate,
                                    TimeSpan newStart, TimeSpan newEnd, int? excludeScheduleId)
        {
            Conflict clash = ReadConflict(busId, driverId, departureDate, newStart, newEnd, excludeScheduleId, null, null);
            if (clash == null) return null;   // slot is free

            return string.Format(CultureInfo.CurrentCulture,
                "Schedule clash. {0} was booked onto \"{1}\" on {2} from {3} while this page "
                + "was open. The lists have been refreshed - choose again.",
                clash.Subject, clash.Route, departureDate.ToString("dd MMM yyyy"), clash.Window);
        }

        /// <summary>The first trip that clashes with the given slot, or null when it is free.</summary>
        private Conflict ReadConflict(int busId, int driverId, DateTime departureDate,
                                      TimeSpan newStart, TimeSpan newEnd, int? excludeScheduleId,
                                      SqlConnection openConnection, SqlTransaction transaction)
        {
            const string query = @"
                SELECT TOP (1)
                       CASE WHEN s.BusID = @BusID THEN 'bus' ELSE 'driver' END AS ClashOn,
                       b.BusNumber,
                       u.FullName    AS DriverName,
                       r.RouteName,
                       s.DepartureTime,
                       s.ArrivalTime
                FROM   Schedules s
                       INNER JOIN Buses   b ON s.BusID    = b.BusID
                       INNER JOIN Drivers d ON s.DriverID = d.DriverID
                       INNER JOIN Users   u ON d.UserID   = u.UserID
                       INNER JOIN Routes  r ON s.RouteID  = r.RouteID
                WHERE  s.DepartureDate = @DepartureDate
                  AND  ISNULL(s.Status, 'Scheduled') <> 'Cancelled'
                  AND  (@ExcludeID IS NULL OR s.ScheduleID <> @ExcludeID)
                  AND  (s.BusID = @BusID OR s.DriverID = @DriverID)
                  AND  @NewStart < ISNULL(s.ArrivalTime, @EndOfDay)
                  AND  @NewEnd   > s.DepartureTime
                ORDER BY s.DepartureTime";

            SqlConnection con = openConnection ?? new SqlConnection(ConnectionString);
            try
            {
                using (var cmd = new SqlCommand(query, con, transaction))
                {
                    cmd.Parameters.Add("@BusID", SqlDbType.Int).Value = busId;
                    cmd.Parameters.Add("@DriverID", SqlDbType.Int).Value = driverId;
                    AddSlotParameters(cmd, departureDate, newStart, newEnd, excludeScheduleId);

                    if (openConnection == null) con.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (!reader.Read()) return null;

                        var existingStart = (TimeSpan)reader["DepartureTime"];
                        return new Conflict
                        {
                            Subject = reader["ClashOn"].ToString() == "bus"
                                ? "Bus " + reader["BusNumber"]
                                : "Driver " + reader["DriverName"],
                            Route = reader["RouteName"].ToString(),
                            Window = existingStart.ToString(@"hh\:mm") + " - " +
                                (reader["ArrivalTime"] == DBNull.Value
                                    ? "open ended"
                                    : ((TimeSpan)reader["ArrivalTime"]).ToString(@"hh\:mm"))
                        };
                    }
                }
            }
            finally
            {
                if (openConnection == null) con.Dispose();
            }
        }

        /// <summary>The trip a new booking would clash with.</summary>
        private sealed class Conflict
        {
            public string Subject { get; set; }
            public string Route { get; set; }
            public string Window { get; set; }

            /// <summary>"Bus FB-01 on East London Express, 06:00 - 09:15" - for a skipped-date list.</summary>
            public string Short()
            {
                return Subject + " on " + Route + ", " + Window;
            }
        }

        private void Save(int busId, int driverId, int routeId, DateTime departureDate,
                          TimeSpan departureTime, TimeSpan? arrivalTime, int? scheduleId,
                          SqlConnection openConnection = null, SqlTransaction transaction = null)
        {
            string query = scheduleId.HasValue
                ? @"UPDATE Schedules
                       SET BusID = @BusID, DriverID = @DriverID, RouteID = @RouteID,
                           DepartureDate = @DepartureDate, DepartureTime = @DepartureTime,
                           ArrivalTime = @ArrivalTime, Status = @Status
                     WHERE ScheduleID = @ID"
                : @"INSERT INTO Schedules
                        (BusID, DriverID, RouteID, DepartureDate, DepartureTime, ArrivalTime, Status)
                    VALUES
                        (@BusID, @DriverID, @RouteID, @DepartureDate, @DepartureTime, @ArrivalTime, @Status)";

            SqlConnection con = openConnection ?? new SqlConnection(ConnectionString);
            try
            {
                using (var cmd = new SqlCommand(query, con, transaction))
                {
                    cmd.Parameters.Add("@BusID", SqlDbType.Int).Value = busId;
                    cmd.Parameters.Add("@DriverID", SqlDbType.Int).Value = driverId;
                    cmd.Parameters.Add("@RouteID", SqlDbType.Int).Value = routeId;
                    cmd.Parameters.Add("@DepartureDate", SqlDbType.Date).Value = departureDate.Date;
                    cmd.Parameters.Add("@DepartureTime", SqlDbType.Time).Value = departureTime;
                    cmd.Parameters.Add("@ArrivalTime", SqlDbType.Time).Value =
                        arrivalTime.HasValue ? (object)arrivalTime.Value : DBNull.Value;

                    // Spec 4.4 - a NEW schedule is always 'Scheduled'. The status dropdown only
                    // has meaning while editing an existing trip, and is hidden on create.
                    cmd.Parameters.Add("@Status", SqlDbType.VarChar, 50).Value =
                        scheduleId.HasValue ? ddlStatus.SelectedValue : "Scheduled";

                    if (scheduleId.HasValue)
                        cmd.Parameters.Add("@ID", SqlDbType.Int).Value = scheduleId.Value;

                    if (openConnection == null) con.Open();
                    cmd.ExecuteNonQuery();
                }
            }
            finally
            {
                if (openConnection == null) con.Dispose();
            }
        }

        // ==================================================================
        //  GRID COMMANDS
        // ==================================================================

        protected void gvSchedules_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            int id;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out id)) return;

            try
            {
                if (e.CommandName == "EditSchedule") LoadSchedule(id);
                else if (e.CommandName == "DeleteSchedule") CancelSchedule(id);
                else if (e.CommandName == "ClearSchedule") SetScheduleCleared(id, true);
                else if (e.CommandName == "RestoreSchedule") SetScheduleCleared(id, false);
            }
            catch (SqlException)
            {
                ShowMessage("That action could not be completed. Please try again.", "error");
            }
        }

        private void LoadSchedule(int id)
        {
            int busId, driverId, routeId;

            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand("SELECT * FROM Schedules WHERE ScheduleID = @ID", con))
            {
                cmd.Parameters.Add("@ID", SqlDbType.Int).Value = id;
                con.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read()) { ShowMessage("That schedule no longer exists.", "warn"); return; }

                    hfScheduleID.Value    = reader["ScheduleID"].ToString();
                    busId                 = Convert.ToInt32(reader["BusID"]);
                    driverId              = Convert.ToInt32(reader["DriverID"]);
                    routeId               = Convert.ToInt32(reader["RouteID"]);
                    txtDepartureDate.Text = Convert.ToDateTime(reader["DepartureDate"]).ToString("yyyy-MM-dd");
                    txtDepartureTime.Text = ((TimeSpan)reader["DepartureTime"]).ToString(@"hh\:mm");
                    txtArrivalTime.Text   = reader["ArrivalTime"] == DBNull.Value
                                            ? string.Empty
                                            : ((TimeSpan)reader["ArrivalTime"]).ToString(@"hh\:mm");
                }
            }

            // A saved arrival time is a decision someone already made. Treat it as
            // user-owned so editing the trip never quietly re-estimates it.
            hfArrivalAuto.Value = string.Empty;
            lblArrivalHint.Text = string.Empty;

            // Reselect, not SelectedValue: an inactive route is not in the list, and
            // assigning a missing value to SelectedValue throws.
            Reselect(ddlRoute, routeId.ToString(CultureInfo.InvariantCulture));

            // Filter to this window BEFORE selecting the bus and driver. hfScheduleID is
            // already set, so this trip is excluded from its own overlap check and its
            // current bus and driver stay in the lists.
            RefreshAvailability();

            Reselect(ddlBus, busId.ToString(CultureInfo.InvariantCulture));
            Reselect(ddlDriver, driverId.ToString(CultureInfo.InvariantCulture));

            // Status only means something on an existing trip, and an existing trip is one
            // row - it does not repeat.
            pnlStatus.Visible = true;
            pnlRepeat.Visible = false;
            lblRepeatHint.Text = string.Empty;
            LoadStatusFor(id);
        }

        private void LoadStatusFor(int id)
        {
            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand("SELECT Status FROM Schedules WHERE ScheduleID = @ID", con))
            {
                cmd.Parameters.Add("@ID", SqlDbType.Int).Value = id;
                con.Open();

                object value = cmd.ExecuteScalar();
                if (value == null || value == DBNull.Value) return;

                ListItem item = ddlStatus.Items.FindByValue(value.ToString());
                if (item == null) return;

                ddlStatus.ClearSelection();
                item.Selected = true;
            }
        }

        /// <summary>
        /// Spec 1.7 / UC5 alternate flow - a trip is CANCELLED, never hard-deleted. The
        /// row survives for the reports, and the clash check ignores cancelled trips so
        /// the bus and driver become bookable again immediately.
        /// </summary>
        private void CancelSchedule(int id)
        {
            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(
                "UPDATE Schedules SET Status = 'Cancelled' WHERE ScheduleID = @ID AND Status <> 'Completed'", con))
            {
                cmd.Parameters.Add("@ID", SqlDbType.Int).Value = id;
                con.Open();

                if (cmd.ExecuteNonQuery() == 0)
                {
                    ShowMessage("A completed trip cannot be cancelled.", "warn");
                    return;
                }
            }

            AuditLog.Write("Cancelled schedule ID: " + id);
            LoadSchedules();
            LoadStats();
            RefreshAvailability();   // that bus and driver are free again - show them
            ShowMessage("Schedule cancelled. The bus and driver are free for that slot again.", "warn");
        }

        // ==================================================================
        //  FORM HELPERS
        // ==================================================================

        protected void btnClear_Click(object sender, EventArgs e) { ClearForm(); }

        protected void btnNew_Click(object sender, EventArgs e)
        {
            ClearForm();
            ShowMessage(string.Empty, "success");
            lblMessage.Visible = false;
        }

        private void ClearForm()
        {
            hfScheduleID.Value      = string.Empty;
            ddlRoute.SelectedIndex  = 0;

            // Addendum A section A1 - back to today, not to blank.
            txtDepartureDate.Text   = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            txtDepartureTime.Text   = string.Empty;
            txtArrivalTime.Text     = string.Empty;
            hfArrivalAuto.Value     = string.Empty;
            lblArrivalHint.Text     = string.Empty;

            ddlStatus.SelectedIndex = 0;
            pnlStatus.Visible       = false;

            ddlRepeat.SelectedValue = RepeatOnce;
            txtRepeatUntil.Text     = string.Empty;
            pnlRepeatUntil.Visible  = false;
            pnlRepeat.Visible       = true;
            lblRepeatHint.Text      = string.Empty;

            LoadAllBuses();
            LoadAllDrivers();
            ShowSlotHint("Pick a route and a departure time - the bus and driver lists will then "
                         + "show only what is free in that window.", false);
        }

        // ------------------------------------------------------------------
        //  CLEARING ROWS FROM THE LIST
        //
        //  Clearing is not deleting. Spec 1.7 keeps history, and a completed trip
        //  is referenced by Tickets and by every report - so the row stays and only
        //  its place on this screen changes.
        // ------------------------------------------------------------------

        /// <summary>
        /// Hides or restores one trip. The status guard is in the WHERE clause, not
        /// just in the markup: the buttons are hidden for a live trip, but a posted
        /// command can name any ScheduleID, so the database is where it is enforced.
        /// </summary>
        private void SetScheduleCleared(int scheduleId, bool cleared)
        {
            const string clear = @"
                UPDATE Schedules
                   SET HiddenAt = GETDATE()
                 WHERE ScheduleID = @ID
                   AND HiddenAt IS NULL
                   AND Status IN ('Completed','Cancelled')";

            const string restore = @"
                UPDATE Schedules
                   SET HiddenAt = NULL
                 WHERE ScheduleID = @ID";

            int changed;
            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(cleared ? clear : restore, con))
            {
                cmd.Parameters.Add("@ID", SqlDbType.Int).Value = scheduleId;
                con.Open();
                changed = cmd.ExecuteNonQuery();
            }

            if (changed == 0)
            {
                ShowMessage(cleared
                    ? "Only a completed or cancelled trip can be cleared. A trip that is still "
                      + "scheduled or on the road stays on the list."
                    : "That trip could not be restored - it may no longer exist.", "warn");
            }
            else
            {
                AuditLog.Write((cleared ? "Cleared" : "Restored") + " schedule " + scheduleId + " on the schedule list");
                ShowMessage(cleared
                    ? "Trip cleared from the list. It is still in the database - choose Show cleared to see it."
                    : "Trip restored to the list.", "success");
            }

            LoadSchedules();
            LoadStats();
        }

        /// <summary>Clears every finished trip still on the list, in one statement.</summary>
        protected void btnClearAllSchedules_Click(object sender, EventArgs e)
        {
            const string query = @"
                UPDATE Schedules
                   SET HiddenAt = GETDATE()
                 WHERE HiddenAt IS NULL
                   AND Status IN ('Completed','Cancelled')";

            int changed;
            try
            {
                using (var con = new SqlConnection(ConnectionString))
                using (var cmd = new SqlCommand(query, con))
                {
                    con.Open();
                    changed = cmd.ExecuteNonQuery();
                }
            }
            catch (SqlException)
            {
                ShowMessage("The list could not be cleared. Please try again.", "error");
                return;
            }

            AuditLog.Write("Cleared " + changed + " finished trips from the schedule list");

            ShowMessage(changed == 0
                ? "There were no finished trips to clear. Trips that are scheduled or on the road stay on the list."
                : changed + " finished trip(s) cleared. Nothing was deleted - choose Show cleared to see them.",
                changed == 0 ? "warn" : "success");

            LoadSchedules();
            LoadStats();
        }

        /// <summary>Switches between the working list and the full history.</summary>
        protected void btnToggleCleared_Click(object sender, EventArgs e)
        {
            ShowCleared = !ShowCleared;
            LoadSchedules();
        }

        /// <summary>Dims a cleared row so it is obviously not part of the working list.</summary>
        protected void gvSchedules_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow) return;

            var row = e.Row.DataItem as DataRowView;
            if (row == null) return;

            if (row["HiddenAt"] != DBNull.Value)
                e.Row.CssClass = (e.Row.CssClass + " is-cleared").Trim();
        }

        private void ShowMessage(string message, string type)
        {
            lblMessage.CssClass = type == "success" ? "msg-success"
                                : type == "warn"    ? "msg-warn"
                                                    : "msg-error";
            lblMessage.Text = message;
            lblMessage.Visible = !string.IsNullOrEmpty(message);
        }
    }
}
