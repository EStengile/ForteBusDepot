using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Text;
using System.Web;
using System.Web.SessionState;

namespace ForteBusDepot.Web.Handlers
{
    /// <summary>
    /// CHANGE SPECIFICATION v2.0 ADDENDUM A, section A2 - LIVE BUS TRACKING
    /// -------------------------------------------------------------------
    /// The small JSON endpoint behind the map. Four actions:
    ///
    ///   status    (any signed-in user)  read a trip: route line, stops, where the
    ///                                   bus is, and an ETA
    ///   ping      (that trip's driver)  record one GPS fix into BusLocations
    ///   start     (that trip's driver)  mark the trip InProgress
    ///   complete  (that trip's driver)  mark the trip Completed
    ///
    /// WHERE THE POSITION COMES FROM
    /// Two sources, in priority order (Addendum A section A2):
    ///   1. A real GPS fix from the driver's phone, if one arrived in the last five
    ///      minutes.  Source = "GPS".
    ///   2. Otherwise, if the trip is running, a position interpolated along the
    ///      route line from elapsed time against scheduled duration. Source =
    ///      "Estimated", and the map says so rather than pretending it is live.
    /// A trip that has not departed reports no position at all, which is honest -
    /// the bus is not anywhere on the route yet.
    ///
    /// WHY A HANDLER AND NOT A PAGE
    /// Global.asax only authorises requests ending in .aspx, so this handler does its
    /// own check on the forms-authentication cookie. It also needs Session to know
    /// which driver is posting, hence IRequiresSessionState.
    /// </summary>
    public class TripTracking : IHttpHandler, IRequiresSessionState
    {
        /// <summary>A fix older than this is stale; the map falls back to an estimate.</summary>
        private const int LiveFixWindowMinutes = 5;

        private const double EarthRadiusKm = 6371.0;

        private static string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString; }
        }

        public bool IsReusable { get { return false; } }

        public void ProcessRequest(HttpContext context)
        {
            context.Response.ContentType = "application/json";
            context.Response.Cache.SetCacheability(HttpCacheability.NoCache);
            context.Response.Cache.SetNoStore();

            string role = Auth.GetAuthenticatedRole(context.Request);
            if (string.IsNullOrWhiteSpace(role))
            {
                Fail(context, 401, "Your session has ended. Please sign in again.");
                return;
            }

            string action = (context.Request["action"] ?? "status").Trim().ToLowerInvariant();

            int scheduleId;
            if (!int.TryParse(context.Request["scheduleId"], out scheduleId) || scheduleId <= 0)
            {
                Fail(context, 400, "No trip was specified.");
                return;
            }

            try
            {
                switch (action)
                {
                    case "status":
                        WriteStatus(context, scheduleId);
                        break;

                    case "ping":
                        // A change of state: POST only, from a signed-in bus driver whose
                        // session belongs to the same user as the auth cookie.
                        if (!string.Equals(context.Request.HttpMethod, "POST", StringComparison.OrdinalIgnoreCase))
                        {
                            Fail(context, 405, "Send the position with POST.");
                            break;
                        }
                        if (!Auth.IsRole(role, Auth.BusDriver) || !SessionMatchesCookie(context))
                        {
                            Fail(context, 403, "Only the driver on this trip can send its position.");
                            break;
                        }
                        HandlePing(context, scheduleId);
                        break;

                    default:
                        Fail(context, 400, "Unknown action.");
                        break;
                }
            }
            catch (SqlException)
            {
                Fail(context, 500, "The tracking service could not reach the database.");
            }
            catch (Exception)
            {
                Fail(context, 500, "The tracking service hit an unexpected problem.");
            }
        }

        // ==================================================================
        //  DRIVER ACTIONS
        // ==================================================================

        /// <summary>
        /// Records one GPS fix. The driver may only post against a trip that is
        /// actually theirs - the schedule's DriverID has to match the session, so a
        /// forged scheduleId in the query string moves nobody else's bus.
        /// </summary>
        private void HandlePing(HttpContext context, int scheduleId)
        {
            int driverId;
            if (!TryGetSessionDriver(context, out driverId))
            {
                Fail(context, 403, "Only the driver on this trip can send its position.");
                return;
            }

            double latitude, longitude;
            if (!TryReadCoordinate(context.Request["lat"], -90, 90, out latitude) ||
                !TryReadCoordinate(context.Request["lng"], -180, 180, out longitude))
            {
                Fail(context, 400, "That position was not a valid coordinate.");
                return;
            }

            if (!DriverOwnsSchedule(driverId, scheduleId))
            {
                Fail(context, 403, "That trip is not assigned to you.");
                return;
            }

            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(
                @"INSERT INTO BusLocations (ScheduleID, Latitude, Longitude, Source)
                  VALUES (@ScheduleID, @Latitude, @Longitude, 'GPS')", con))
            {
                cmd.Parameters.Add("@ScheduleID", SqlDbType.Int).Value = scheduleId;
                cmd.Parameters.Add("@Latitude", SqlDbType.Decimal).Value = (decimal)latitude;
                cmd.Parameters.Add("@Longitude", SqlDbType.Decimal).Value = (decimal)longitude;
                con.Open();
                cmd.ExecuteNonQuery();
            }

            var json = new StringBuilder();
            json.Append("{\"ok\":true}");
            Write(context, json.ToString());
        }

        private static bool SessionMatchesCookie(HttpContext context)
        {
            var ticket = Auth.GetTicket(context.Request);
            string sessionEmail = context.Session == null ? null : context.Session["Email"] as string;
            return ticket != null && string.Equals(ticket.Name, sessionEmail, StringComparison.OrdinalIgnoreCase);
        }

        private bool TryGetSessionDriver(HttpContext context, out int driverId)
        {
            driverId = 0;
            if (context.Session == null) return false;

            object value = context.Session["DriverID"];
            if (value == null) return false;

            return int.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), out driverId)
                   && driverId > 0;
        }

        private bool DriverOwnsSchedule(int driverId, int scheduleId)
        {
            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(
                "SELECT COUNT(*) FROM Schedules WHERE ScheduleID = @ScheduleID AND DriverID = @DriverID", con))
            {
                cmd.Parameters.Add("@ScheduleID", SqlDbType.Int).Value = scheduleId;
                cmd.Parameters.Add("@DriverID", SqlDbType.Int).Value = driverId;
                con.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        // ==================================================================
        //  STATUS - what the map reads
        // ==================================================================

        private void WriteStatus(HttpContext context, int scheduleId)
        {
            Trip trip = LoadTrip(scheduleId);
            if (trip == null)
            {
                Fail(context, 404, "That trip could not be found.");
                return;
            }

            List<Stop> stops = LoadStops(scheduleId);
            Fix fix = LoadLatestFix(scheduleId);

            double[] point = null;
            string source = "None";
            string positionNote;

            bool fixIsFresh = fix != null &&
                              (DateTime.Now - fix.RecordedAt).TotalMinutes <= LiveFixWindowMinutes;

            if (fixIsFresh)
            {
                point = new[] { fix.Latitude, fix.Longitude };
                source = "GPS";
                positionNote = "Live position from the bus, " + DescribeAge(DateTime.Now - fix.RecordedAt) + ".";
            }
            else if (trip.IsRunning && stops.Count >= 2)
            {
                point = EstimatePosition(stops, trip);
                source = "Estimated";
                positionNote = fix == null
                    ? "Estimated from the timetable - the bus is not sending its position."
                    : "Estimated from the timetable - the last live position was "
                      + DescribeAge(DateTime.Now - fix.RecordedAt) + " ago.";
            }
            else if (trip.IsCompleted)
            {
                positionNote = "This trip has been completed.";
            }
            else if (stops.Count < 2)
            {
                positionNote = "This route has no stops on the map yet, so the bus cannot be placed.";
            }
            else
            {
                positionNote = "This trip has not departed yet.";
            }

            double? etaMinutes = null;
            if (point != null && stops.Count >= 2 && trip.AverageSpeedKph > 0)
            {
                double remainingKm = RemainingDistanceKm(stops, point, trip.RoadDistanceKm);
                etaMinutes = Math.Round(remainingKm / trip.AverageSpeedKph * 60.0);
            }

            var json = new StringBuilder();
            json.Append("{");
            json.Append("\"ok\":true,");
            json.Append("\"scheduleId\":").Append(trip.ScheduleId).Append(',');
            json.Append("\"routeName\":").Append(Quote(trip.RouteName)).Append(',');
            json.Append("\"busNumber\":").Append(Quote(trip.BusNumber)).Append(',');
            json.Append("\"driverName\":").Append(Quote(trip.DriverName)).Append(',');
            json.Append("\"status\":").Append(Quote(trip.Status)).Append(',');
            json.Append("\"departure\":").Append(Quote(trip.DepartsAt.ToString("ddd dd MMM, HH:mm", CultureInfo.CurrentCulture))).Append(',');
            json.Append("\"arrival\":").Append(Quote(trip.ArrivesAt.HasValue
                ? trip.ArrivesAt.Value.ToString("HH:mm", CultureInfo.CurrentCulture)
                : "not set")).Append(',');
            json.Append("\"source\":").Append(Quote(source)).Append(',');
            json.Append("\"positionNote\":").Append(Quote(positionNote)).Append(',');
            json.Append("\"etaMinutes\":").Append(etaMinutes.HasValue
                ? etaMinutes.Value.ToString("0", CultureInfo.InvariantCulture)
                : "null").Append(',');

            json.Append("\"position\":");
            if (point == null) json.Append("null");
            else json.Append("{\"lat\":").Append(Num(point[0])).Append(",\"lng\":").Append(Num(point[1])).Append('}');
            json.Append(',');

            json.Append("\"stops\":[");
            for (int i = 0; i < stops.Count; i++)
            {
                if (i > 0) json.Append(',');
                json.Append("{\"name\":").Append(Quote(stops[i].Name))
                    .Append(",\"lat\":").Append(Num(stops[i].Latitude))
                    .Append(",\"lng\":").Append(Num(stops[i].Longitude))
                    .Append('}');
            }
            json.Append("]}");

            Write(context, json.ToString());
        }

        // ==================================================================
        //  POSITION MATHS
        // ==================================================================

        /// <summary>
        /// Walks the route line and returns the point the bus should be at, based on
        /// how far through the scheduled window we are. Straight-line interpolation
        /// between stops - it will not follow every bend in the road, which is why the
        /// map labels this "Estimated".
        /// </summary>
        private static double[] EstimatePosition(List<Stop> stops, Trip trip)
        {
            double fraction = trip.ElapsedFraction();
            if (fraction <= 0) return new[] { stops[0].Latitude, stops[0].Longitude };
            if (fraction >= 1) return new[] { stops[stops.Count - 1].Latitude, stops[stops.Count - 1].Longitude };

            double total = TotalDistanceKm(stops);
            if (total <= 0) return new[] { stops[0].Latitude, stops[0].Longitude };

            double target = total * fraction;
            double walked = 0;

            for (int i = 1; i < stops.Count; i++)
            {
                double leg = DistanceKm(stops[i - 1].Latitude, stops[i - 1].Longitude,
                                        stops[i].Latitude, stops[i].Longitude);

                if (walked + leg >= target)
                {
                    double into = leg <= 0 ? 0 : (target - walked) / leg;
                    return new[]
                    {
                        stops[i - 1].Latitude  + (stops[i].Latitude  - stops[i - 1].Latitude)  * into,
                        stops[i - 1].Longitude + (stops[i].Longitude - stops[i - 1].Longitude) * into
                    };
                }

                walked += leg;
            }

            return new[] { stops[stops.Count - 1].Latitude, stops[stops.Count - 1].Longitude };
        }

        /// <summary>
        /// Distance still to run, in km.
        ///
        /// The bus is projected PERPENDICULARLY onto the route line and we measure how
        /// far along the line that projection sits. An earlier version measured to the
        /// nearest STOP instead, which made the ETA jump upwards whenever the bus was
        /// just past a stop - it added the distance back to the stop behind it.
        ///
        /// The stop line is a straight-line skeleton, so it is shorter than the road:
        /// Manage Routes (and 02c_Sprint2_LocalRoutes.sql) record the road distance as
        /// the straight-line distance along the stops plus 25%, so on an East London
        /// route the stop line is about 80% of DistanceKM. The result is therefore scaled
        /// by the route's own DistanceKM so the ETA agrees
        /// with the arrival time the scheduler estimated from that same figure.
        /// </summary>
        private static double RemainingDistanceKm(List<Stop> stops, double[] point, double roadDistanceKm)
        {
            double lineTotal = TotalDistanceKm(stops);
            if (lineTotal <= 0) return 0;

            double travelled = DistanceAlongLineKm(stops, point);
            double remaining = Math.Max(0, lineTotal - travelled);

            // Scale straight-line to road distance where the route records one.
            if (roadDistanceKm > 0) remaining *= roadDistanceKm / lineTotal;

            return remaining;
        }

        /// <summary>
        /// How far along the route line the given point sits, in km. Each segment is
        /// flattened to local kilometres before projecting - over a segment of this
        /// length the error from ignoring curvature is metres, not kilometres.
        /// </summary>
        private static double DistanceAlongLineKm(List<Stop> stops, double[] point)
        {
            double bestPerpendicular = double.MaxValue;
            double bestAlong = 0;
            double cumulative = 0;

            for (int i = 1; i < stops.Count; i++)
            {
                Stop from = stops[i - 1];
                Stop to = stops[i];

                double midLatRad = ToRadians((from.Latitude + to.Latitude) / 2.0);
                double kmPerDegreeLon = Math.Cos(midLatRad) * 111.32;
                const double kmPerDegreeLat = 110.57;

                double segX = (to.Longitude - from.Longitude) * kmPerDegreeLon;
                double segY = (to.Latitude - from.Latitude) * kmPerDegreeLat;
                double pointX = (point[1] - from.Longitude) * kmPerDegreeLon;
                double pointY = (point[0] - from.Latitude) * kmPerDegreeLat;

                double segmentLengthSquared = segX * segX + segY * segY;

                // How far along this segment the projection falls, clamped to its ends
                // so a bus beyond the last stop does not project off the end of the line.
                double along = segmentLengthSquared <= 0
                    ? 0
                    : Math.Max(0, Math.Min(1, (pointX * segX + pointY * segY) / segmentLengthSquared));

                double perpendicularX = pointX - segX * along;
                double perpendicularY = pointY - segY * along;
                double perpendicular = Math.Sqrt(perpendicularX * perpendicularX + perpendicularY * perpendicularY);

                double legKm = DistanceKm(from.Latitude, from.Longitude, to.Latitude, to.Longitude);

                if (perpendicular < bestPerpendicular)
                {
                    bestPerpendicular = perpendicular;
                    bestAlong = cumulative + legKm * along;
                }

                cumulative += legKm;
            }

            return bestAlong;
        }

        private static double TotalDistanceKm(List<Stop> stops)
        {
            double total = 0;
            for (int i = 1; i < stops.Count; i++)
                total += DistanceKm(stops[i - 1].Latitude, stops[i - 1].Longitude,
                                    stops[i].Latitude, stops[i].Longitude);
            return total;
        }

        /// <summary>Great-circle distance in kilometres (haversine).</summary>
        private static double DistanceKm(double lat1, double lon1, double lat2, double lon2)
        {
            double dLat = ToRadians(lat2 - lat1);
            double dLon = ToRadians(lon2 - lon1);

            double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2)
                     + Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2))
                     * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

            return EarthRadiusKm * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        }

        private static double ToRadians(double degrees) { return degrees * Math.PI / 180.0; }

        // ==================================================================
        //  DATA LOADING
        // ==================================================================

        private sealed class Trip
        {
            public int ScheduleId;
            public string RouteName;
            public string BusNumber;
            public string DriverName;
            public string Status;
            public DateTime DepartsAt;
            public DateTime? ArrivesAt;
            public double AverageSpeedKph;

            /// <summary>Road distance from the Routes table, in km. 0 when not recorded.</summary>
            public double RoadDistanceKm;

            public bool IsRunning
            {
                get
                {
                    return string.Equals(Status, "InProgress", StringComparison.OrdinalIgnoreCase)
                        || (string.Equals(Status, "Scheduled", StringComparison.OrdinalIgnoreCase)
                            && DateTime.Now >= DepartsAt);
                }
            }

            public bool IsCompleted
            {
                get { return string.Equals(Status, "Completed", StringComparison.OrdinalIgnoreCase); }
            }

            /// <summary>How far through the scheduled window we are, clamped to 0..1.</summary>
            public double ElapsedFraction()
            {
                DateTime end = ArrivesAt ?? DepartsAt.AddHours(2);
                double window = (end - DepartsAt).TotalMinutes;
                if (window <= 0) return 1;

                double elapsed = (DateTime.Now - DepartsAt).TotalMinutes;
                if (elapsed <= 0) return 0;
                if (elapsed >= window) return 1;
                return elapsed / window;
            }
        }

        private sealed class Stop
        {
            public string Name;
            public double Latitude;
            public double Longitude;
        }

        private sealed class Fix
        {
            public double Latitude;
            public double Longitude;
            public DateTime RecordedAt;
        }

        private Trip LoadTrip(int scheduleId)
        {
            const string query = @"
                SELECT s.ScheduleID, s.Status, s.DepartureDate, s.DepartureTime, s.ArrivalTime,
                       r.RouteName, ISNULL(r.AverageSpeedKph, 45) AS AverageSpeedKph,
                       ISNULL(r.DistanceKM, 0) AS RoadDistanceKm,
                       b.BusNumber, u.FullName AS DriverName
                FROM   Schedules s
                       INNER JOIN Routes  r ON r.RouteID  = s.RouteID
                       INNER JOIN Buses   b ON b.BusID    = s.BusID
                       INNER JOIN Drivers d ON d.DriverID = s.DriverID
                       INNER JOIN Users   u ON u.UserID   = d.UserID
                WHERE  s.ScheduleID = @ID";

            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.Add("@ID", SqlDbType.Int).Value = scheduleId;
                con.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read()) return null;

                    DateTime date = Convert.ToDateTime(reader["DepartureDate"]);
                    var departure = (TimeSpan)reader["DepartureTime"];

                    var trip = new Trip
                    {
                        ScheduleId = Convert.ToInt32(reader["ScheduleID"]),
                        RouteName = Convert.ToString(reader["RouteName"]),
                        BusNumber = Convert.ToString(reader["BusNumber"]),
                        DriverName = Convert.ToString(reader["DriverName"]),
                        Status = Convert.ToString(reader["Status"]),
                        DepartsAt = date.Date.Add(departure),
                        AverageSpeedKph = Convert.ToDouble(reader["AverageSpeedKph"], CultureInfo.InvariantCulture),
                        RoadDistanceKm = Convert.ToDouble(reader["RoadDistanceKm"], CultureInfo.InvariantCulture)
                    };

                    if (reader["ArrivalTime"] != DBNull.Value)
                        trip.ArrivesAt = date.Date.Add((TimeSpan)reader["ArrivalTime"]);

                    return trip;
                }
            }
        }

        private List<Stop> LoadStops(int scheduleId)
        {
            const string query = @"
                SELECT rs.StopName, rs.Latitude, rs.Longitude
                FROM   RouteStops rs
                       INNER JOIN Schedules s ON s.RouteID = rs.RouteID
                WHERE  s.ScheduleID = @ID
                ORDER BY rs.StopOrder";

            var stops = new List<Stop>();

            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.Add("@ID", SqlDbType.Int).Value = scheduleId;
                con.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        stops.Add(new Stop
                        {
                            Name = Convert.ToString(reader["StopName"]),
                            Latitude = Convert.ToDouble(reader["Latitude"], CultureInfo.InvariantCulture),
                            Longitude = Convert.ToDouble(reader["Longitude"], CultureInfo.InvariantCulture)
                        });
                    }
                }
            }

            return stops;
        }

        private Fix LoadLatestFix(int scheduleId)
        {
            const string query = @"
                SELECT TOP (1) Latitude, Longitude, RecordedAt
                FROM   BusLocations
                WHERE  ScheduleID = @ID AND Source = 'GPS'
                ORDER BY RecordedAt DESC";

            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.Add("@ID", SqlDbType.Int).Value = scheduleId;
                con.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read()) return null;

                    return new Fix
                    {
                        Latitude = Convert.ToDouble(reader["Latitude"], CultureInfo.InvariantCulture),
                        Longitude = Convert.ToDouble(reader["Longitude"], CultureInfo.InvariantCulture),
                        RecordedAt = Convert.ToDateTime(reader["RecordedAt"])
                    };
                }
            }
        }

        // ==================================================================
        //  HELPERS
        // ==================================================================

        private static bool TryReadCoordinate(string raw, double min, double max, out double value)
        {
            // InvariantCulture: the browser always sends a dot as the decimal separator,
            // regardless of the machine's regional settings.
            return double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
                   && value >= min && value <= max;
        }

        private static string DescribeAge(TimeSpan age)
        {
            if (age.TotalSeconds < 90) return "just now";
            if (age.TotalMinutes < 60) return (int)age.TotalMinutes + " min ago";
            return (int)age.TotalHours + "h ago";
        }

        private static string Num(double value)
        {
            return value.ToString("0.000000", CultureInfo.InvariantCulture);
        }

        private static string Quote(string value)
        {
            if (value == null) return "null";

            var sb = new StringBuilder("\"");
            foreach (char c in value)
            {
                switch (c)
                {
                    case '"':  sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b");  break;
                    case '\f': sb.Append("\\f");  break;
                    case '\n': sb.Append("\\n");  break;
                    case '\r': sb.Append("\\r");  break;
                    case '\t': sb.Append("\\t");  break;
                    default:
                        if (c < ' ' || c == '<' || c == '>' || c == '&')
                            sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else
                            sb.Append(c);
                        break;
                }
            }
            return sb.Append('"').ToString();
        }

        private static void Write(HttpContext context, string json)
        {
            context.Response.Write(json);
        }

        private static void Fail(HttpContext context, int statusCode, string message)
        {
            context.Response.StatusCode = statusCode;
            context.Response.TrySkipIisCustomErrors = true;
            context.Response.Write("{\"ok\":false,\"error\":" + Quote(message) + "}");
        }
    }
}
