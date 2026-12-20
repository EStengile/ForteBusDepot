using System;
using System.Data;
using System.Web.UI;
using System.Data.SqlClient;
using System.Configuration;

namespace ForteBusDepot.Web.MasterPages
{
    public partial class ViewSchedules : System.Web.UI.Page
    {
        SqlConnection con = new SqlConnection( ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString );

        public string ScheduleStatusClass(string status)
        {
            if (string.IsNullOrEmpty(status))
                return "status status--unknown";

            switch (status.ToLower())
            {
                case "scheduled":
                    return "status status--blue";

                case "delayed":
                    return "status status--red";

                case "completed":
                    return "status status--green";

                case "cancelled":
                    return "status status--gray";

                default:
                    return "status status--unknown";
            }
        }


        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                LoadSchedules();
            }
        }

        private void LoadSchedules()
        {
            string query = @"
        SELECT 
            r.RouteName,
            b.BusNumber,
            s.DepartureDate,
            s.DepartureTime,
            s.ArrivalTime,
            s.Status
        FROM Schedules s
        INNER JOIN Routes r ON s.RouteID = r.RouteID
        INNER JOIN Buses b ON s.BusID = b.BusID
        WHERE s.DepartureDate >= CAST(GETDATE() AS DATE)
        ORDER BY s.DepartureDate, s.DepartureTime";

            SqlDataAdapter da = new SqlDataAdapter(query, con);
            DataTable dt = new DataTable();
            da.Fill(dt);

            gvSchedules.DataSource = dt;
            gvSchedules.DataBind();
            ShowCount(dt.Rows.Count);
        }

        /// <summary>November 2026: replaces the fixed "8 trips - preview" label.</summary>
        private void ShowCount(int trips)
        {
            litTripCount.Text = trips == 1 ? "1 trip" : trips + " trips";
        }

        protected void btnSearch_Click(object sender, EventArgs e)
        {
            string search = txtSearch.Text.Trim();

            string query = @"
        SELECT 
            r.RouteName,
            b.BusNumber,
            s.DepartureDate,
            s.DepartureTime,
            s.ArrivalTime,
            s.Status
        FROM Schedules s
        INNER JOIN Routes r ON s.RouteID = r.RouteID
        INNER JOIN Buses b ON s.BusID = b.BusID
        WHERE s.DepartureDate >= CAST(GETDATE() AS DATE)
        AND (
            r.RouteName LIKE '%' + @search + '%'
            OR b.BusNumber LIKE '%' + @search + '%'
        )
        ORDER BY s.DepartureDate, s.DepartureTime";

            SqlCommand cmd = new SqlCommand(query, con);
            cmd.Parameters.AddWithValue("@search", search);

            SqlDataAdapter da = new SqlDataAdapter(cmd);
            DataTable dt = new DataTable();
            da.Fill(dt);

            gvSchedules.DataSource = dt;
            gvSchedules.DataBind();
            ShowCount(dt.Rows.Count);
        }

      
      
    }
}
