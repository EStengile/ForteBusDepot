using System;
using System.Data;
using System.Web.UI;
using System.Data.SqlClient;
using System.Configuration;

namespace ForteBusDepot.Web.MasterPages
{
    public partial class Home : System.Web.UI.Page
    {
        SqlConnection con = new SqlConnection( ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString );


        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                LoadRoutes();
                LoadDelays();
            }
        }

        private void LoadRoutes()
        {
            string query = @"
            SELECT 
                RouteName,
                StartLocation,
                EndLocation,
                EstimatedDuration,
                DistanceKM
            FROM Routes
            WHERE IsActive = 1";

            SqlDataAdapter da = new SqlDataAdapter(query, con);
            DataTable dt = new DataTable();
            da.Fill(dt);

            gvRoutes.DataSource = dt;
            gvRoutes.DataBind();

            // November 2026: the counts were typed into the page (6 routes, 5 on time,
            // 3 alerts) and never changed. They now come from the database.
            litRouteCount.Text = dt.Rows.Count.ToString();
            litRouteTag.Text = dt.Rows.Count == 1 ? "1 active route" : dt.Rows.Count + " active routes";

            LoadTodayCount();
        }

        /// <summary>Today's trips, not counting cancelled ones, split into completed and still to come.</summary>
        private void LoadTodayCount()
        {
            const string query = @"
            SELECT COUNT(*) AS Total,
                   SUM(CASE WHEN Status = 'Completed' THEN 1 ELSE 0 END) AS Done
            FROM   Schedules
            WHERE  DepartureDate = CAST(GETDATE() AS DATE)
              AND  ISNULL(Status, '') <> 'Cancelled'";

            using (SqlCommand cmd = new SqlCommand(query, con))
            {
                con.Open();
                try
                {
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            int total = Convert.ToInt32(reader["Total"]);
                            int done = reader["Done"] == DBNull.Value ? 0 : Convert.ToInt32(reader["Done"]);

                            litTripsToday.Text = total.ToString();
                            litTripsTodayMeta.Text = total == 0
                                ? "None scheduled"
                                : done + " completed, " + (total - done) + " to come";
                        }
                    }
                }
                finally
                {
                    con.Close();
                }
            }
        }

        private void LoadDelays()
        {
            string query = @"
            SELECT 
                r.RouteName,
                dr.ReportType,
                dr.Description,
                dr.ReportDate,
                ISNULL(dr.Status, 'Open') AS Status
            FROM DriverReports dr
            INNER JOIN Schedules s ON dr.ScheduleID = s.ScheduleID
            INNER JOIN Routes r ON s.RouteID = r.RouteID
            -- November 2026: every unresolved report, not only Open ones. A delay the
            -- administrator has picked up (In Progress) is still a live delay for
            -- passengers, so it stays listed until it is Resolved.
            WHERE ISNULL(dr.Status, 'Open') NOT IN ('Resolved', 'Closed')
            ORDER BY dr.ReportDate DESC";

            SqlDataAdapter da = new SqlDataAdapter(query, con);
            DataTable dt = new DataTable();
            da.Fill(dt);

            gvDelays.DataSource = dt;
            gvDelays.DataBind();

            litAlertCount.Text = dt.Rows.Count.ToString();
        }
    }
}
