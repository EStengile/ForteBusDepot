using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web.UI;
using ForteBusDepot.Web;

namespace ForteBusDepot.Web.MasterPages
{
    /// <summary>
    /// Maintenance Staff dashboard.
    ///
    /// PRESENTATION PASS (Sprint 2)
    /// ----------------------------
    /// The four figures and the two grids are the same data read by the same
    /// queries. What changed:
    ///   * the four separate COUNT round trips are one query;
    ///   * a class-level SqlConnection that was opened and closed by hand in each
    ///     method is replaced by a `using` block per method, so a query that throws
    ///     can no longer leave the connection open for the life of the request;
    ///   * the page is wrapped in try/catch and reports through the master's alert
    ///     banner rather than showing a yellow screen (spec 1.5);
    ///   * row counts feed the section headings and the hero plate.
    /// </summary>
    public partial class Dashboard : System.Web.UI.Page
    {
        private string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack) return;

            try
            {
                LoadStats();
                LoadBreakdowns();
                LoadServices();
            }
            catch (SqlException)
            {
                var master = Master as ForteBusDepot.Web.MaintenanceStaff;
                if (master != null)
                    master.AlertMessage = "The workshop figures could not be loaded. Please try again shortly.";
            }
        }

        /// <summary>Fleet size, work in progress, work waiting, and what is late.</summary>
        private void LoadStats()
        {
            // Overdue = buses whose current next-service date has passed
            // (MaintenanceView.CurrentServiceSql), whatever the job's status.
            const string query = @"
                SELECT
                    (SELECT COUNT(*) FROM Buses)                                AS TotalBuses,
                    (SELECT COUNT(*) FROM Maintenance
                      WHERE Status = 'In Progress')                             AS ActiveJobs,
                    (SELECT COUNT(*) FROM Maintenance
                      WHERE Status = 'Pending')                                 AS PendingJobs,
                    (" + MaintenanceView.OverdueCountSql + @")                  AS OverdueServices";

            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(query, con))
            {
                con.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read()) return;

                    string total = ReadCount(reader, "TotalBuses");

                    lblTotalBuses.Text        = total;
                    lblActiveMaintenance.Text = ReadCount(reader, "ActiveJobs");
                    lblPendingRepairs.Text    = ReadCount(reader, "PendingJobs");
                    lblOverdue.Text           = ReadCount(reader, "OverdueServices");

                    litFleetPlate.Text = total + (total == "1" ? " bus" : " buses");
                }
            }
        }

        /// <summary>
        /// The ten most recent mechanical reports from drivers.
        ///
        /// This used to read WHERE ReportType = 'Breakdown', which meant a Fuel Problem -
        /// one of the five types the driver's form offers, and squarely a workshop job -
        /// was written to the database and shown to nobody. Both mechanical types are now
        /// listed, unresolved ones first, and the panel links to the queue where they can
        /// actually be picked up and resolved.
        ///
        /// The type list comes from DriverReportService so this panel and the queue cannot
        /// disagree about what "mechanical" means.
        /// </summary>
        private void LoadBreakdowns()
        {
            const string query = @"
                SELECT TOP (10)
                       b.BusNumber, r.ReportType, r.Description, r.ReportDate,
                       ISNULL(r.Status, 'Open') AS Status
                FROM   DriverReports r
                       LEFT JOIN Schedules s ON r.ScheduleID = s.ScheduleID
                       LEFT JOIN Buses     b ON s.BusID      = b.BusID
                WHERE  r.ReportType IN ('Breakdown', 'Fuel Problem')
                ORDER BY CASE WHEN ISNULL(r.Status,'Open') NOT IN ('Resolved','Closed')
                              THEN 0 ELSE 1 END,
                         r.ReportDate DESC";

            DataTable table = Query(query);
            gvBreakdowns.DataSource = table;
            gvBreakdowns.DataBind();

            litBreakdownCount.Text = Rows(table, "report");
        }

        /// <summary>
        /// Each bus's current next service, soonest (or most overdue) first. Read from
        /// MaintenanceView.CurrentServiceSql, so a completed service still shows when
        /// the next one is due.
        /// </summary>
        private void LoadServices()
        {
            const string query = @"
                SELECT b.BusNumber, m.MaintenanceType, m.NextServiceDate, m.Status,
                       1 AS IsCurrent
                FROM   (" + MaintenanceView.CurrentServiceSql + @") cur
                       INNER JOIN Maintenance m ON m.MaintenanceID = cur.MaintenanceID
                       INNER JOIN Buses b ON b.BusID = m.BusID
                ORDER BY m.NextServiceDate ASC";

            DataTable table = Query(query);
            gvServices.DataSource = table;
            gvServices.DataBind();

            litServiceCount.Text = Rows(table, "service");
        }

        private DataTable Query(string sql)
        {
            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            using (var adapter = new SqlDataAdapter(cmd))
            {
                var table = new DataTable();
                adapter.Fill(table);
                return table;
            }
        }

        private static string ReadCount(SqlDataReader reader, string column)
        {
            object value = reader[column];
            return value == DBNull.Value ? "0" : Convert.ToInt32(value).ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>"3 reports" / "1 report" for the count on a section heading.</summary>
        private static string Rows(DataTable table, string noun)
        {
            int count = table == null ? 0 : table.Rows.Count;
            if (count == 0) return string.Empty;
            return count + " " + noun + (count == 1 ? string.Empty : "s");
        }
    }
}
