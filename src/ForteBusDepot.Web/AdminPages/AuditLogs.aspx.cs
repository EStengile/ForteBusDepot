using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace ForteBusDepot.Web.MasterPages
{
    public partial class AuditLogs : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack) LoadAuditLogs();
        }

        private void LoadAuditLogs()
        {
            const string query = @"SELECT TOP (200) a.LogID, ISNULL(a.ActionPerformed, 'System activity') AS Action,
                ISNULL(u.FullName, 'System') AS [User], ISNULL(CONVERT(varchar(16), a.ActionDate, 120), '') AS Date
                FROM dbo.AuditLogs AS a LEFT JOIN dbo.Users AS u ON u.UserID = a.UserID
                ORDER BY a.ActionDate DESC, a.LogID DESC";
            using (var adapter = new SqlDataAdapter(query, ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString))
            {
                var logs = new DataTable();
                adapter.Fill(logs);
                gvAuditLogs.DataSource = logs;
                gvAuditLogs.DataBind();
            }
        }
    }
}
