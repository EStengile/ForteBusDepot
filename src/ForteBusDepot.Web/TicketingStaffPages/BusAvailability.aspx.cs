using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace ForteBusDepot.Web.MasterPages
{
    public partial class BusAvailability : System.Web.UI.Page
    {

        SqlConnection con = new SqlConnection(ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString);

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Master is global::ForteBusDepot.Web.Admin adminMaster)
                adminMaster.PageBreadcrumb = "Bus Availability";

            if (!IsPostBack)
            {
                LoadAvailability();
            }
        }

        protected void btnSearch_Click(object sender, EventArgs e)
        {
            LoadAvailability();
        }

        private void LoadAvailability()
        {
            con.Open();

            SqlCommand cmd = new SqlCommand(@"
                SELECT 
                    b.BusNumber,
                    r.RouteName,
                    s.DepartureDate,
                    s.DepartureTime,
                    b.Capacity,

                    COUNT(t.TicketID) AS BookedSeats,

                    (b.Capacity - COUNT(t.TicketID)) AS AvailableSeats,

                    CASE 
                        WHEN COUNT(t.TicketID) >= b.Capacity THEN 'FULL'
                        ELSE 'AVAILABLE'
                    END AS Status

                FROM Schedules s
                INNER JOIN Buses b ON s.BusID = b.BusID
                INNER JOIN Routes r ON s.RouteID = r.RouteID
                LEFT JOIN Tickets t ON s.ScheduleID = t.ScheduleID

                WHERE 1=1
            ", con);

            if (!string.IsNullOrEmpty(txtSearch.Text))
            {
                cmd.CommandText += @"
                    AND (b.BusNumber LIKE '%' + @Search + '%'
                    OR r.RouteName LIKE '%' + @Search + '%')
                ";

                cmd.Parameters.AddWithValue("@Search", txtSearch.Text);
            }

            cmd.CommandText += @"
                GROUP BY 
                    b.BusNumber,
                    r.RouteName,
                    s.DepartureDate,
                    s.DepartureTime,
                    b.Capacity
                ORDER BY s.DepartureDate, s.DepartureTime
            ";

            SqlDataAdapter da = new SqlDataAdapter(cmd);
            DataTable dt = new DataTable();
            da.Fill(dt);

            gvAvailability.DataSource = dt;
            gvAvailability.DataBind();

            con.Close();
        }
    }
}