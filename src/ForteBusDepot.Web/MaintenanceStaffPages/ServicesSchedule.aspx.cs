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
    public partial class ServicesSchedule : System.Web.UI.Page
    {
        SqlConnection con = new SqlConnection(ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString);
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                ddlFilter.SelectedValue = "ALL";
                LoadServices("ALL");
            }
        }

        protected void ddlFilter_SelectedIndexChanged(object sender, EventArgs e)
        {
            LoadServices(ddlFilter.SelectedValue);
        }

        private void LoadServices(string filter)
        {
            // IsCurrent = 1 on the row that holds the bus's current next-service date
            // (MaintenanceView.CurrentServiceSql). Upcoming and Overdue are judged on
            // that row only, whatever its status: a routine service saved as Completed
            // still says when the next one is due.
            string query = @"
                SELECT 
                    b.BusNumber,
                    m.MaintenanceType,
                    m.MaintenanceDate,
                    m.NextServiceDate,
                    m.Status,
                    CASE WHEN cur.MaintenanceID IS NULL THEN 0 ELSE 1 END AS IsCurrent
                FROM Maintenance m
                INNER JOIN Buses b ON m.BusID = b.BusID
                LEFT JOIN (" + ForteBusDepot.Web.MaintenanceView.CurrentServiceSql + @") cur
                       ON cur.MaintenanceID = m.MaintenanceID
                -- Inspections are Maintenance rows since the BusConditions merge;
                -- they are recorded on Bus Condition, not worked as jobs.
                WHERE ISNULL(m.MaintenanceType, '') <> 'Inspection'
            ";

            if (filter == "UPCOMING")
            {
                query += " AND cur.MaintenanceID IS NOT NULL AND m.NextServiceDate >= CAST(GETDATE() AS DATE)";
            }
            else if (filter == "OVERDUE")
            {
                query += " AND cur.MaintenanceID IS NOT NULL AND m.NextServiceDate < CAST(GETDATE() AS DATE)";
            }
            else if (filter == "COMPLETED")
            {
                query += " AND m.Status = 'Completed'";
            }

            query += " ORDER BY m.NextServiceDate ASC";

            con.Open();

            SqlCommand cmd = new SqlCommand(query, con);

            SqlDataAdapter da = new SqlDataAdapter(cmd);
            DataTable dt = new DataTable();
            da.Fill(dt);

            gvServices.DataSource = dt;
            gvServices.DataBind();

            litResultCount.Text = dt.Rows.Count == 1
                ? "1 service"
                : dt.Rows.Count + " services";

            con.Close();
        }
    }
}