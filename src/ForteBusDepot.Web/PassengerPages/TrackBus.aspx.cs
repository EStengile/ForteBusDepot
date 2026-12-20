using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace ForteBusDepot.Web.MasterPages
{
    /// <summary>
    /// Passenger bus tracking.
    ///
    /// CHANGE SPECIFICATION v2.0 ADDENDUM A, sections A1 and A2
    /// -------------------------------------------------------
    /// The Sprint 1 version asked the passenger to type a Ticket ID or Schedule ID
    /// into a box before it would show them anything. That is exactly the pattern the
    /// Sprint 1 feedback objected to: the system already knows which trips this
    /// passenger has booked, so asking them to look up and retype an identifier is
    /// work the system should have done (section A1).
    ///
    /// This version opens on the passenger's own next trip. The dropdown is there only
    /// to switch between several booked trips - it is pre-selected, not a search box.
    ///
    /// DEMO FALLBACK
    /// A passenger with no tickets yet would otherwise see an empty screen, so the
    /// list falls back to the depot's upcoming departures. That is genuinely useful
    /// (someone deciding whether to travel can watch a route before booking) and it
    /// means the map always has something to show.
    ///
    /// Everything after page load is done by the script against
    /// Handlers/TripTracking.ashx - no postbacks, so the map does not flash and the
    /// selection is never lost.
    /// </summary>
    public partial class TrackBus : System.Web.UI.Page
    {
        private const int MaxTripsListed = 20;

        private string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack) return;

            try
            {
                LoadTrips();
            }
            catch (SqlException)
            {
                ShowNothingToTrack("Trip information could not be loaded just now. "
                                 + "Please try again in a moment.");
            }
        }

        private void LoadTrips()
        {
            string email = Convert.ToString(Session["Email"]);

            DataTable trips = string.IsNullOrWhiteSpace(email)
                ? new DataTable()
                : QueryBookedTrips(email);

            bool booked = trips.Rows.Count > 0;

            if (!booked)
            {
                trips = QueryUpcomingDepartures();
            }

            if (trips.Rows.Count == 0)
            {
                ShowNothingToTrack("There are no upcoming departures to track at the moment. "
                                 + "Once a trip is scheduled it will appear here automatically.");
                return;
            }

            foreach (DataRow row in trips.Rows)
            {
                ddlTrip.Items.Add(new ListItem(Describe(row),
                    Convert.ToString(row["ScheduleID"], CultureInfo.InvariantCulture)));
            }

            pnlTracking.Visible = true;
            pnlNoTrips.Visible = !booked;

            if (!booked)
            {
                litNoTrips.Text = "You have no booked trips yet, so this is showing the depot&rsquo;s "
                                + "upcoming departures. Book a ticket and your own trip will open here "
                                + "automatically.";
                pnlNoTrips.Visible = true;
            }
        }

        /// <summary>
        /// Trips this passenger holds a ticket for. Matched on the signed-in email
        /// because Passengers is still a separate table from Users - unifying the two
        /// is deferred to Sprint 3 (spec v1.0 Part 2, explicit keep list).
        /// </summary>
        private DataTable QueryBookedTrips(string email)
        {
            const string query = @"
                SELECT DISTINCT TOP (@Max)
                       s.ScheduleID, r.RouteName, s.DepartureDate, s.DepartureTime
                FROM   Tickets   t
                       INNER JOIN Passengers p ON p.PassengerID = t.PassengerID
                       INNER JOIN Schedules  s ON s.ScheduleID  = t.ScheduleID
                       INNER JOIN Routes     r ON r.RouteID     = s.RouteID
                WHERE  p.Email = @Email
                  AND  ISNULL(s.Status,'Scheduled') <> 'Cancelled'
                  AND  (s.DepartureDate >= CAST(GETDATE() AS DATE)
                        OR ISNULL(s.Status,'Scheduled') = 'InProgress')
                ORDER BY s.DepartureDate, s.DepartureTime";

            return Query(query, cmd =>
            {
                cmd.Parameters.Add("@Email", SqlDbType.VarChar, 100).Value = email;
                cmd.Parameters.Add("@Max", SqlDbType.Int).Value = MaxTripsListed;
            });
        }

        private DataTable QueryUpcomingDepartures()
        {
            const string query = @"
                SELECT TOP (@Max)
                       s.ScheduleID, r.RouteName, s.DepartureDate, s.DepartureTime
                FROM   Schedules s
                       INNER JOIN Routes r ON r.RouteID = s.RouteID
                WHERE  ISNULL(s.Status,'Scheduled') <> 'Cancelled'
                  AND  (s.DepartureDate >= CAST(GETDATE() AS DATE)
                        OR ISNULL(s.Status,'Scheduled') = 'InProgress')
                ORDER BY s.DepartureDate, s.DepartureTime";

            return Query(query, cmd => cmd.Parameters.Add("@Max", SqlDbType.Int).Value = MaxTripsListed);
        }

        private DataTable Query(string sql, Action<SqlCommand> addParameters)
        {
            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                addParameters(cmd);

                using (var adapter = new SqlDataAdapter(cmd))
                {
                    var table = new DataTable();
                    adapter.Fill(table);
                    return table;
                }
            }
        }

        /// <summary>"Mdantsane - Fri 28 Aug, 08:00" - a trip described the way a person would.</summary>
        private static string Describe(DataRow row)
        {
            DateTime date = Convert.ToDateTime(row["DepartureDate"]);
            var departure = (TimeSpan)row["DepartureTime"];

            return Convert.ToString(row["RouteName"]).Trim()
                 + " - " + date.ToString("ddd dd MMM", CultureInfo.CurrentCulture)
                 + ", " + departure.ToString(@"hh\:mm");
        }

        private void ShowNothingToTrack(string message)
        {
            pnlTracking.Visible = false;
            pnlNoTrips.Visible = true;
            litNoTrips.Text = message;
        }
    }
}
