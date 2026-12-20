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
    public partial class RepairLogs : System.Web.UI.Page
    {
        SqlConnection con = new SqlConnection(ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString);
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                LoadRepairLogs();
            }
        }

        protected void btnFilter_Click(object sender, EventArgs e)
        {
            LoadRepairLogs();
        }

        /// <summary>Clears both filters and shows the whole history again.</summary>
        protected void btnReset_Click(object sender, EventArgs e)
        {
            txtSearchBus.Text = string.Empty;
            ddlStatus.SelectedValue = "ALL";
            LoadRepairLogs();
        }

        private void LoadRepairLogs()
        {
            string query = @"
                SELECT 
                    b.BusNumber,
                    m.MaintenanceType,
                    m.Description,
                    m.MaintenanceDate,
                    m.NextServiceDate,
                    m.Cost,
                    m.Status
                FROM Maintenance m
                INNER JOIN Buses b ON m.BusID = b.BusID
                -- Inspections are Maintenance rows since the BusConditions merge;
                -- they are recorded on Bus Condition, not worked as jobs.
                WHERE ISNULL(m.MaintenanceType, '') <> 'Inspection'
            ";

            // Filter by bus number
            if (!string.IsNullOrEmpty(txtSearchBus.Text))
            {
                query += " AND b.BusNumber LIKE '%' + @BusNumber + '%'";
            }

            // Filter by status
            if (ddlStatus.SelectedValue != "ALL")
            {
                query += " AND m.Status = @Status";
            }

            query += " ORDER BY m.MaintenanceDate DESC";

            con.Open();

            SqlCommand cmd = new SqlCommand(query, con);

            if (!string.IsNullOrEmpty(txtSearchBus.Text))
                cmd.Parameters.AddWithValue("@BusNumber", txtSearchBus.Text);

            if (ddlStatus.SelectedValue != "ALL")
                cmd.Parameters.AddWithValue("@Status", ddlStatus.SelectedValue);

            SqlDataAdapter da = new SqlDataAdapter(cmd);
            DataTable dt = new DataTable();
            da.Fill(dt);

            gvRepairLogs.DataSource = dt;
            gvRepairLogs.DataBind();

            litResultCount.Text = dt.Rows.Count == 1
                ? "1 repair"
                : dt.Rows.Count + " repairs";

            con.Close();
        }
    }
}