using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Text;
using System.Web.Script.Serialization;
using System.Web.UI;
using System.Web.UI.WebControls;
using ForteBusDepot.Web;

namespace ForteBusDepot.Web.MasterPages
{
    /// <summary>
    /// UC4 - Manage Routes.
    ///
    /// CHANGE SPECIFICATION v1.0
    ///   1.5  Server-side validation: route name required; Start and End locations
    ///        required and must differ; Distance must parse as a decimal greater than
    ///        zero. Every handler is wrapped in try/catch reporting through lblMessage.
    ///   1.7  Safe delete: a route referenced by any schedule is deactivated
    ///        (IsActive = 0) instead of being removed, with a count in the message.
    ///        Only an unreferenced route is physically deleted.
    ///
    /// SPRINT 2 - MAP PICKER (Addendum A section A2)
    /// ---------------------------------------------
    /// The RouteStops table has existed since the A5 schema delta - "ordered stops
    /// with coordinates, so a route can be drawn on a map and a destination picked" -
    /// but only a seed script ever wrote to it, so any route created through this
    /// screen was invisible on every map in the system. This page now writes it.
    ///
    ///   * The stops placed on the map arrive as JSON in hfStops.
    ///   * They are written to RouteStops as StopOrder 1..n, in the same transaction
    ///     as the Routes row, so a route can never be half-mapped.
    ///   * StopOrder 1 is the start, StopOrder n is the destination. There is no
    ///     second copy of the coordinates on Routes to keep in step - which is why
    ///     this feature needs NO schema change, and the ERD is unaffected.
    ///   * Handlers/TripTracking.ashx already reads RouteStops, so a route mapped
    ///     here is immediately drawable on the driver's My Schedule map and the
    ///     passenger's Track Bus map.
    ///
    /// WHY THE COORDINATES ARE BOUNDS-CHECKED
    /// -------------------------------------
    /// Forte is a single-town depot and the group's decision is that routes stay
    /// local to East London. The map will not pan outside that box, but a browser
    /// can post anything, so the box is enforced here as well - a rejected save
    /// says which stop is outside the service area rather than failing silently.
    ///
    /// NOTE ON EstimatedDuration (spec Part 2.5, [VOTE])
    /// -------------------------------------------------
    /// The recommendation is to DROP this free-text column, because duration is already
    /// expressed by each trip's departure and arrival times in Schedules. Until the vote
    /// is recorded the column is still written, but the value is now validated rather
    /// than accepted blind. If the vote goes the recommended way, delete the three lines
    /// marked [PART-2.5] and drop txtDuration from the markup and designer.
    /// </summary>
    public partial class ManageRoutes : System.Web.UI.Page
    {
        // East London service area. Kept here, next to the validation that uses it,
        // and mirrored by EL_BOUNDS in the page's map script.
        private const double MinLatitude  = -33.15;
        private const double MaxLatitude  = -32.80;
        private const double MinLongitude =  27.55;
        private const double MaxLongitude =  28.20;

        /// <summary>One stop as the map posts it. Property names match the JSON exactly.</summary>
        public class MapStop
        {
            public string name { get; set; }
            public double lat { get; set; }
            public double lng { get; set; }
        }

        private string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack) return;

            try { LoadRoutes(); LoadStats(); }
            catch (SqlException) { ShowMessage("The route list could not be loaded.", "error"); }
        }

        // ------------------------------------------------------------------
        //  LOADING
        // ------------------------------------------------------------------

        /// <summary>
        /// True while the list is showing rows that have been cleared. ViewState, not
        /// Session, so two administrators do not change each other's view.
        /// </summary>
        private bool ShowCleared
        {
            get { return ViewState["ShowCleared"] != null && (bool)ViewState["ShowCleared"]; }
            set { ViewState["ShowCleared"] = value; }
        }

        private void LoadRoutes()
        {
            // StopCount drives the "Map" column: an unmapped route cannot be drawn
            // for the driver or the passenger, and that is worth seeing in the list.
            // HiddenAt IS NULL is the cleared filter - a cleared route is still a
            // route, it is just off the working list.
            const string query = @"
                SELECT r.RouteID, r.RouteName, r.StartLocation, r.EndLocation,
                       r.EstimatedDuration, r.DistanceKM, r.IsActive, r.HiddenAt,
                       (SELECT COUNT(*) FROM RouteStops s WHERE s.RouteID = r.RouteID) AS StopCount
                FROM   Routes r
                WHERE  (@ShowCleared = 1 OR r.HiddenAt IS NULL)
                ORDER BY r.RouteID DESC";

            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.Add("@ShowCleared", SqlDbType.Bit).Value = ShowCleared;

                using (var adapter = new SqlDataAdapter(cmd))
                {
                    var table = new DataTable();
                    adapter.Fill(table);
                    gvRoutes.DataSource = table;
                    gvRoutes.DataBind();
                }
            }

            UpdateClearedNote();
        }

        /// <summary>
        /// Says how many routes are off the list, so a shrinking table is never a
        /// mystery - clearing must not look like losing.
        /// </summary>
        private void UpdateClearedNote()
        {
            int cleared;
            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand("SELECT COUNT(*) FROM Routes WHERE HiddenAt IS NOT NULL", con))
            {
                con.Open();
                cleared = Convert.ToInt32(cmd.ExecuteScalar());
            }

            btnToggleCleared.Text = ShowCleared ? "Hide cleared" : "Show cleared";
            btnClearAllRoutes.Visible = !ShowCleared;

            if (cleared == 0)
            {
                lblClearedNote.Text = "Nothing has been cleared. An inactive route can be cleared "
                                    + "from the list without being deleted.";
                btnToggleCleared.Visible = false;
                return;
            }

            btnToggleCleared.Visible = true;
            lblClearedNote.Text = ShowCleared
                ? "Showing <strong>all " + cleared + " cleared</strong> route(s) as well. They are still in the database."
                : "<strong>" + cleared + "</strong> cleared route(s) are hidden from this list. Nothing was deleted.";
        }

        // ------------------------------------------------------------------
        //  CLEARING ROWS FROM THE LIST
        // ------------------------------------------------------------------

        /// <summary>
        /// Hides or restores one route. The IsActive guard is in the WHERE clause and
        /// not only in the markup: the button is hidden for an active route, but a
        /// posted command can name any RouteID.
        /// </summary>
        private void SetRouteCleared(int routeId, bool cleared)
        {
            const string clear = @"
                UPDATE Routes
                   SET HiddenAt = GETDATE()
                 WHERE RouteID = @ID
                   AND HiddenAt IS NULL
                   AND ISNULL(IsActive, 1) = 0";

            const string restore = "UPDATE Routes SET HiddenAt = NULL WHERE RouteID = @ID";

            int changed;
            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(cleared ? clear : restore, con))
            {
                cmd.Parameters.Add("@ID", SqlDbType.Int).Value = routeId;
                con.Open();
                changed = cmd.ExecuteNonQuery();
            }

            if (changed == 0)
            {
                ShowMessage(cleared
                    ? "Only an inactive route can be cleared. Deactivate it first - an active "
                      + "route is still being assigned trips and stays on the list."
                    : "That route could not be restored - it may no longer exist.", "warn");
            }
            else
            {
                AuditLog.Write((cleared ? "Cleared" : "Restored") + " route " + routeId + " on the route list");
                ShowMessage(cleared
                    ? "Route cleared from the list. It is still in the database - choose Show cleared to see it."
                    : "Route restored to the list.", "success");
            }

            LoadRoutes();
            LoadStats();
        }

        /// <summary>Clears every inactive route still on the list.</summary>
        protected void btnClearAllRoutes_Click(object sender, EventArgs e)
        {
            const string query = @"
                UPDATE Routes
                   SET HiddenAt = GETDATE()
                 WHERE HiddenAt IS NULL
                   AND ISNULL(IsActive, 1) = 0";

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

            AuditLog.Write("Cleared " + changed + " inactive routes from the route list");

            ShowMessage(changed == 0
                ? "There were no inactive routes to clear. Active routes stay on the list."
                : changed + " inactive route(s) cleared. Nothing was deleted - choose Show cleared to see them.",
                changed == 0 ? "warn" : "success");

            LoadRoutes();
            LoadStats();
        }

        /// <summary>Switches between the working list and everything.</summary>
        protected void btnToggleCleared_Click(object sender, EventArgs e)
        {
            ShowCleared = !ShowCleared;
            LoadRoutes();
        }

        /// <summary>Dims a cleared row so it is obviously not part of the working list.</summary>
        protected void gvRoutes_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow) return;

            var row = e.Row.DataItem as DataRowView;
            if (row == null) return;

            if (row["HiddenAt"] != DBNull.Value)
                e.Row.CssClass = (e.Row.CssClass + " is-cleared").Trim();
        }

        /// <summary>One round trip instead of three - the old version opened three commands.</summary>
        private void LoadStats()
        {
            const string query = @"
                SELECT COUNT(*)                                                AS Total,
                       SUM(CASE WHEN ISNULL(IsActive,1) = 1 THEN 1 ELSE 0 END) AS Active,
                       SUM(CASE WHEN ISNULL(IsActive,1) = 0 THEN 1 ELSE 0 END) AS Inactive
                FROM   Routes";

            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(query, con))
            {
                con.Open();
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read()) return;
                    lblTotalRoutes.Text    = ReadCount(reader, "Total");
                    lblActiveRoutes.Text   = ReadCount(reader, "Active");
                    lblInactiveRoutes.Text = ReadCount(reader, "Inactive");
                }
            }
        }

        private static string ReadCount(SqlDataReader reader, string column)
        {
            object value = reader[column];
            return value == DBNull.Value ? "0" : Convert.ToInt32(value).ToString(CultureInfo.InvariantCulture);
        }

        // ------------------------------------------------------------------
        //  SAVE
        // ------------------------------------------------------------------

        protected void btnSave_Click(object sender, EventArgs e)
        {
            Page.Validate();
            if (!Page.IsValid) { ShowMessage("Please correct the highlighted fields.", "error"); return; }

            string routeName = txtRouteName.Text.Trim();
            string start     = txtStartLocation.Text.Trim();
            string end       = txtEndLocation.Text.Trim();
            string duration  = txtDuration.Text.Trim();          // [PART-2.5]

            // ---------- Required fields ----------
            if (string.IsNullOrWhiteSpace(routeName))
            { ShowMessage("Enter a route name.", "error"); return; }

            if (string.IsNullOrWhiteSpace(start))
            { ShowMessage("Enter the start location.", "error"); return; }

            if (string.IsNullOrWhiteSpace(end))
            { ShowMessage("Enter the end location.", "error"); return; }

            if (string.Equals(start, end, StringComparison.OrdinalIgnoreCase))
            { ShowMessage("The start and end locations cannot be the same place.", "error"); return; }

            // ---------- Distance: positive decimal ----------
            decimal distance;
            if (!TryParseDistance(txtDistance.Text, out distance))
            {
                // The received value is quoted back deliberately. The first version of
                // this check said only "must be a number" while the box visibly
                // contained one, which told nobody anything.
                ShowMessage("Distance must be a number, for example 42.5. It received \""
                            + txtDistance.Text.Trim() + "\".", "error");
                return;
            }

            if (distance <= 0)
            { ShowMessage("Distance must be greater than zero.", "error"); return; }

            if (distance > 5000)
            { ShowMessage("Distance looks incorrect. Enter a value under 5000 km.", "error"); return; }

            // ---------- The map: at least a start and a destination ----------
            List<MapStop> stops;
            string stopError;
            if (!TryReadStops(out stops, out stopError))
            { ShowMessage(stopError, "error"); return; }

            bool isNew = string.IsNullOrWhiteSpace(hfRouteID.Value);

            const string insertRoute = @"
                INSERT INTO Routes
                       (RouteName, StartLocation, EndLocation, EstimatedDuration, DistanceKM, IsActive)
                VALUES (@RouteName, @Start, @End, @Duration, @Distance, @IsActive);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            const string updateRoute = @"
                UPDATE Routes
                   SET RouteName = @RouteName, StartLocation = @Start, EndLocation = @End,
                       EstimatedDuration = @Duration, DistanceKM = @Distance, IsActive = @IsActive
                 WHERE RouteID = @ID";

            try
            {
                using (var con = new SqlConnection(ConnectionString))
                {
                    con.Open();

                    // The route and its stops are one unit of work. A route saved with
                    // half its stops would draw a line that stops in the middle of town.
                    using (SqlTransaction tx = con.BeginTransaction())
                    {
                        int routeId;

                        using (var cmd = new SqlCommand(isNew ? insertRoute : updateRoute, con, tx))
                        {
                            cmd.Parameters.Add("@RouteName", SqlDbType.VarChar, 100).Value = routeName;
                            cmd.Parameters.Add("@Start", SqlDbType.VarChar, 100).Value = start;
                            cmd.Parameters.Add("@End", SqlDbType.VarChar, 100).Value = end;
                            cmd.Parameters.Add("@Duration", SqlDbType.VarChar, 50).Value =   // [PART-2.5]
                                string.IsNullOrWhiteSpace(duration) ? (object)DBNull.Value : duration;
                            cmd.Parameters.Add("@Distance", SqlDbType.Decimal).Value = distance;

                            // Spec 4.4 - a new route is active; the dropdown only matters on edit.
                            cmd.Parameters.Add("@IsActive", SqlDbType.Bit).Value =
                                isNew ? true : ddlStatus.SelectedValue == "1";

                            if (isNew)
                            {
                                routeId = Convert.ToInt32(cmd.ExecuteScalar());
                            }
                            else
                            {
                                routeId = Convert.ToInt32(hfRouteID.Value);
                                cmd.Parameters.Add("@ID", SqlDbType.Int).Value = routeId;
                                cmd.ExecuteNonQuery();
                            }
                        }

                        SaveStops(con, tx, routeId, stops);

                        tx.Commit();
                    }
                }

                AuditLog.Write((isNew ? "Added" : "Updated") + " route " + routeName
                               + " (" + stops.Count + " stops mapped)");
                ClearForm();
                LoadRoutes();
                LoadStats();
                ShowMessage((isNew ? "Route added" : "Route updated")
                            + " and mapped with " + stops.Count + " stops. It is now drawn on the "
                            + "driver and passenger maps.", "success");
            }
            catch (SqlException ex)
            {
                if (ex.Number == 2601 || ex.Number == 2627)
                    ShowMessage("A route with that name already exists.", "error");
                else
                    ShowMessage("The route could not be saved. Please try again.", "error");
            }
            catch (Exception)
            {
                ShowMessage("Something went wrong while saving the route.", "error");
            }
        }

        /// <summary>
        /// Parses a distance that may have been TYPED by a person or WRITTEN by the map.
        ///
        /// THE BUG THIS FIXES
        ///   The map fills this box from JavaScript, and JavaScript always writes an
        ///   invariant "21.1" with a dot. The server parsed it with
        ///   CultureInfo.CurrentCulture - the regional settings of the machine IIS is
        ///   running on. Where those use a COMMA as the decimal separator, "21.1" is
        ///   not a valid number: the dot is neither the decimal separator nor the
        ///   group separator, so TryParse fails. The page then reported "Distance must
        ///   be a number" about a number it had auto-filled itself.
        ///
        ///   Both forms are now accepted, so the page behaves the same on a machine set
        ///   to South African, British or United States regional settings.
        /// </summary>
        private static bool TryParseDistance(string text, out decimal value)
        {
            value = 0m;
            if (string.IsNullOrWhiteSpace(text)) return false;

            // Thousands separators: en-ZA uses a space, and a non-breaking space
            // survives a copy-paste out of a spreadsheet.
            text = text.Trim().Replace(" ", string.Empty).Replace("\u00A0", string.Empty);

            // 1. However this machine is configured.
            if (decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, out value))
                return true;

            // 2. The invariant form the map writes.
            if (decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out value))
                return true;

            // 3. A lone comma, on a machine that expects a dot: "21,1" means 21.1.
            if (text.IndexOf(',') >= 0 && text.IndexOf('.') < 0)
                return decimal.TryParse(text.Replace(',', '.'), NumberStyles.Number,
                                        CultureInfo.InvariantCulture, out value);

            return false;
        }

        /// <summary>
        /// Replaces this route's stops. Delete-then-insert rather than a diff: the list
        /// is short, StopOrder has to stay contiguous, and RouteStops is referenced by
        /// nothing, so nothing can be orphaned by the delete.
        /// </summary>
        private static void SaveStops(SqlConnection con, SqlTransaction tx, int routeId, List<MapStop> stops)
        {
            using (var del = new SqlCommand("DELETE FROM RouteStops WHERE RouteID = @RouteID", con, tx))
            {
                del.Parameters.Add("@RouteID", SqlDbType.Int).Value = routeId;
                del.ExecuteNonQuery();
            }

            const string insert = @"
                INSERT INTO RouteStops (RouteID, StopName, Latitude, Longitude, StopOrder)
                VALUES (@RouteID, @StopName, @Latitude, @Longitude, @StopOrder)";

            for (int i = 0; i < stops.Count; i++)
            {
                using (var cmd = new SqlCommand(insert, con, tx))
                {
                    cmd.Parameters.Add("@RouteID", SqlDbType.Int).Value = routeId;
                    cmd.Parameters.Add("@StopName", SqlDbType.VarChar, 100).Value = stops[i].name;
                    cmd.Parameters.Add("@Latitude", SqlDbType.Decimal).Value = (decimal)stops[i].lat;
                    cmd.Parameters.Add("@Longitude", SqlDbType.Decimal).Value = (decimal)stops[i].lng;
                    cmd.Parameters.Add("@StopOrder", SqlDbType.Int).Value = i + 1;
                    cmd.ExecuteNonQuery();
                }
            }
        }

        /// <summary>
        /// Reads hfStops and checks it. Everything here is a browser-supplied value,
        /// so nothing is trusted: the JSON may be malformed, the list may be too short,
        /// a name may be blank, and a coordinate may be anywhere on earth.
        /// </summary>
        private bool TryReadStops(out List<MapStop> stops, out string error)
        {
            stops = new List<MapStop>();
            error = null;

            string json = hfStops.Value;
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Place at least a start and a destination on the map before saving.";
                return false;
            }

            try
            {
                var serializer = new JavaScriptSerializer();
                stops = serializer.Deserialize<List<MapStop>>(json) ?? new List<MapStop>();
            }
            catch (Exception)
            {
                error = "The map data could not be read. Clear the stops and place them again.";
                return false;
            }

            if (stops.Count < 2)
            {
                error = "A route needs at least two stops - a start and a destination.";
                return false;
            }

            if (stops.Count > 25)
            {
                error = "A route can have at most 25 stops.";
                return false;
            }

            for (int i = 0; i < stops.Count; i++)
            {
                MapStop s = stops[i];

                if (string.IsNullOrWhiteSpace(s.name))
                {
                    error = "Stop " + (i + 1) + " has no name. Every stop needs one - it is what "
                          + "the passenger and the driver read on the map.";
                    return false;
                }

                s.name = s.name.Trim();
                if (s.name.Length > 100) s.name = s.name.Substring(0, 100);

                if (s.lat < MinLatitude || s.lat > MaxLatitude ||
                    s.lng < MinLongitude || s.lng > MaxLongitude)
                {
                    error = "\"" + s.name + "\" is outside the East London service area. "
                          + "Forte runs local routes only - move that stop back inside the map.";
                    return false;
                }
            }

            return true;
        }

        // ------------------------------------------------------------------
        //  GRID COMMANDS
        // ------------------------------------------------------------------

        protected void gvRoutes_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            int routeId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out routeId)) return;

            try
            {
                if (e.CommandName == "EditRoute") LoadRoute(routeId);
                else if (e.CommandName == "DeleteRoute") DeactivateOrDeleteRoute(routeId);
                else if (e.CommandName == "ClearRoute") SetRouteCleared(routeId, true);
                else if (e.CommandName == "RestoreRoute") SetRouteCleared(routeId, false);
            }
            catch (SqlException)
            {
                ShowMessage("That action could not be completed. Please try again.", "error");
            }
        }

        private void LoadRoute(int id)
        {
            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand("SELECT * FROM Routes WHERE RouteID = @ID", con))
            {
                cmd.Parameters.Add("@ID", SqlDbType.Int).Value = id;
                con.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read()) { ShowMessage("That route no longer exists.", "warn"); return; }

                    hfRouteID.Value       = reader["RouteID"].ToString();
                    txtRouteName.Text     = reader["RouteName"].ToString();
                    txtStartLocation.Text = reader["StartLocation"].ToString();
                    txtEndLocation.Text   = reader["EndLocation"].ToString();
                    txtDuration.Text      = reader["EstimatedDuration"].ToString();   // [PART-2.5]
                    txtDistance.Text      = reader["DistanceKM"] == DBNull.Value
                                            ? string.Empty
                                            : Convert.ToDecimal(reader["DistanceKM"]).ToString("0.##", CultureInfo.CurrentCulture);

                    bool isActive = reader["IsActive"] == DBNull.Value || Convert.ToBoolean(reader["IsActive"]);
                    ddlStatus.SelectedValue = isActive ? "1" : "0";
                }
            }

            // The map opens on the route being edited rather than empty, so an edit
            // adjusts the existing line instead of starting again.
            hfStops.Value = LoadStopsJson(id);
        }

        /// <summary>
        /// This route's stops as the JSON the map script expects. Built by hand rather
        /// than with a serializer so the numbers are written with invariant decimal
        /// points - a comma decimal separator would produce JSON the browser cannot parse.
        /// </summary>
        private string LoadStopsJson(int routeId)
        {
            const string query = @"
                SELECT StopName, Latitude, Longitude
                FROM   RouteStops
                WHERE  RouteID = @RouteID
                ORDER BY StopOrder";

            var json = new StringBuilder("[");
            bool first = true;

            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.Add("@RouteID", SqlDbType.Int).Value = routeId;
                con.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        if (!first) json.Append(',');
                        first = false;

                        json.Append("{\"name\":\"")
                            .Append(JsonEscape(Convert.ToString(reader["StopName"])))
                            .Append("\",\"lat\":")
                            .Append(Convert.ToDecimal(reader["Latitude"]).ToString("0.000000", CultureInfo.InvariantCulture))
                            .Append(",\"lng\":")
                            .Append(Convert.ToDecimal(reader["Longitude"]).ToString("0.000000", CultureInfo.InvariantCulture))
                            .Append('}');
                    }
                }
            }

            return json.Append(']').ToString();
        }

        private static string JsonEscape(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            return value.Replace("\\", "\\\\").Replace("\"", "\\\"")
                        .Replace("\r", " ").Replace("\n", " ");
        }

        /// <summary>
        /// SPEC 1.7 - SAFE DELETE.
        /// Schedules.RouteID is a NOT NULL foreign key, so deleting a route that is in use
        /// would throw a constraint error straight into a yellow screen. Instead the route
        /// is deactivated: it disappears from the Assign Schedules dropdown but every past
        /// trip still resolves to a real route name in the reports.
        /// </summary>
        private void DeactivateOrDeleteRoute(int id)
        {
            const string countQuery = @"
                SELECT (SELECT COUNT(*) FROM Schedules WHERE RouteID = @ID) AS ScheduleCount,
                       (SELECT RouteName FROM Routes   WHERE RouteID = @ID) AS RouteName";

            int scheduleCount;
            string routeName;

            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(countQuery, con))
            {
                cmd.Parameters.Add("@ID", SqlDbType.Int).Value = id;
                con.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read()) { ShowMessage("That route no longer exists.", "warn"); return; }
                    scheduleCount = Convert.ToInt32(reader["ScheduleCount"]);
                    routeName     = reader["RouteName"] == DBNull.Value ? "?" : reader["RouteName"].ToString();
                }
            }

            if (scheduleCount == 0)
            {
                // RouteStops has a foreign key to Routes, so its rows go first or the
                // delete is refused by the constraint.
                using (var con = new SqlConnection(ConnectionString))
                {
                    con.Open();
                    using (SqlTransaction tx = con.BeginTransaction())
                    {
                        using (var stops = new SqlCommand("DELETE FROM RouteStops WHERE RouteID = @ID", con, tx))
                        {
                            stops.Parameters.Add("@ID", SqlDbType.Int).Value = id;
                            stops.ExecuteNonQuery();
                        }

                        using (var cmd = new SqlCommand("DELETE FROM Routes WHERE RouteID = @ID", con, tx))
                        {
                            cmd.Parameters.Add("@ID", SqlDbType.Int).Value = id;
                            cmd.ExecuteNonQuery();
                        }

                        tx.Commit();
                    }
                }

                AuditLog.Write("Deleted route " + routeName + " (no schedules)");
                LoadRoutes();
                LoadStats();
                ShowMessage("Route \"" + routeName + "\" was deleted. No trips referenced it.", "success");
                return;
            }

            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand("UPDATE Routes SET IsActive = 0 WHERE RouteID = @ID", con))
            {
                cmd.Parameters.Add("@ID", SqlDbType.Int).Value = id;
                con.Open();
                cmd.ExecuteNonQuery();
            }

            AuditLog.Write("Deactivated route " + routeName);
            LoadRoutes();
            LoadStats();

            ShowMessage(string.Format(CultureInfo.CurrentCulture,
                "Cannot delete \"{0}\" - it is used by {1} schedule(s). The route has been " +
                "deactivated instead, so it can no longer be assigned but its trip history stays intact.",
                routeName, scheduleCount), "warn");
        }

        // ------------------------------------------------------------------
        //  FORM HELPERS
        // ------------------------------------------------------------------

        protected void btnClear_Click(object sender, EventArgs e) { ClearForm(); }

        protected void btnNew_Click(object sender, EventArgs e)
        {
            ClearForm();
            lblMessage.Visible = false;
        }

        private void ClearForm()
        {
            hfRouteID.Value = string.Empty;
            hfStops.Value = string.Empty;
            txtRouteName.Text = string.Empty;
            txtStartLocation.Text = string.Empty;
            txtEndLocation.Text = string.Empty;
            txtDuration.Text = string.Empty;
            txtDistance.Text = string.Empty;
            ddlStatus.SelectedIndex = 0;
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
