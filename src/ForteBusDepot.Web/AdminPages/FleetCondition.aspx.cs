using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Web.UI.WebControls;
using ForteBusDepot.Web;
using ForteBusDepot.Core.Maintenance;

namespace ForteBusDepot.Web.MasterPages
{
    /// <summary>
    /// Fleet Condition (System Administrator).
    ///
    /// OPERATIONS PASS (October 2026)
    /// ------------------------------
    /// "The administrator should see bus conditions inspected by maintenance."
    /// Inspections were stored in BusConditions and shown only on the maintenance
    /// portal, so the person who assigns buses to trips could not see whether a bus
    /// had failed its last check. Since the merge, an inspection is a Maintenance row
    /// (MaintenanceType = 'Inspection') with a derived ConditionRating and its
    /// checklist in ChecklistResults, and this page reads exactly those rows.
    ///
    /// The page is deliberately read-only. Maintenance Staff record; the
    /// administrator sees the result and decides what to do with the bus.
    ///
    ///   * Latest condition per bus, worst first - unroadworthy, then poor, then any
    ///     bus never inspected, then fair, then good.
    ///   * The checklist behind any inspection, item by item.
    ///   * Inspection history, filterable by bus.
    /// </summary>
    public partial class FleetCondition : System.Web.UI.Page
    {
        /// <summary>A bus not inspected within this many days counts as overdue.</summary>
        private const int InspectionIntervalDays = 30;

        private string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Master is global::ForteBusDepot.Web.Admin adminMaster)
                adminMaster.PageBreadcrumb = "Fleet Condition";

            if (IsPostBack) return;

            try
            {
                LoadBusFilter();
                LoadFleet();
                LoadHistory();
            }
            catch (SqlException)
            {
                ShowMessage("Inspection data could not be loaded. Check that 04_Sprint3_OperationsPass.sql has been run.");
            }
        }

        // ------------------------------------------------------------------
        //  LATEST CONDITION PER BUS
        // ------------------------------------------------------------------

        private void LoadFleet()
        {
            string query = @"
                SELECT b.BusID, b.BusNumber, ISNULL(b.Model, '') AS Model,
                       li.MaintenanceID, li.MaintenanceDate, li.ConditionRating,
                       li.FailedItems, ISNULL(li.ChecklistCount, 0) AS ChecklistCount,
                       (SELECT COUNT(*)
                          FROM Maintenance j
                         WHERE j.BusID = b.BusID
                           AND ISNULL(j.MaintenanceType, '') <> @Inspection
                           AND ISNULL(j.Status, 'Pending') <> 'Completed') AS OpenJobs
                FROM   Buses b
                       OUTER APPLY (
                           SELECT TOP (1) m.MaintenanceID, m.MaintenanceDate, m.ConditionRating,
                                  " + MaintenanceChecklist.FailedItemsSql + @" AS FailedItems,
                                  (SELECT COUNT(*) FROM ChecklistResults c
                                    WHERE c.MaintenanceID = m.MaintenanceID) AS ChecklistCount
                           FROM   Maintenance m
                           WHERE  m.BusID = b.BusID
                             AND  m.MaintenanceType = @Inspection
                           ORDER BY m.MaintenanceDate DESC, m.MaintenanceID DESC) li
                WHERE  ISNULL(b.Status, 'Active') <> 'Retired'
                ORDER BY CASE
                             WHEN li.ConditionRating IN ('Unroadworthy', 'Out of Service') THEN 0
                             WHEN li.ConditionRating = 'Poor'  THEN 1
                             WHEN li.MaintenanceID IS NULL     THEN 2
                             WHEN li.ConditionRating = 'Fair'  THEN 3
                             ELSE 4
                         END,
                         li.MaintenanceDate,
                         b.BusNumber";

            DataTable table = Query(query);

            gvFleet.DataSource = table;
            gvFleet.DataBind();

            // ---- headline figures, from the same rows the table shows ----
            DateTime cutoff = DateTime.Today.AddDays(-InspectionIntervalDays);
            int buses = table.Rows.Count;
            int inspectedRecently = 0, unroadworthy = 0, degraded = 0;

            foreach (DataRow row in table.Rows)
            {
                string rating = Convert.ToString(row["ConditionRating"]);

                if (row["MaintenanceDate"] != DBNull.Value &&
                    Convert.ToDateTime(row["MaintenanceDate"]).Date >= cutoff)
                    inspectedRecently++;

                if (rating == MaintenanceChecklist.RatingUnroadworthy || rating == "Out of Service") unroadworthy++;
                else if (rating == MaintenanceChecklist.RatingPoor || rating == MaintenanceChecklist.RatingFair) degraded++;
            }

            lblInspected.Text = inspectedRecently.ToString(CultureInfo.CurrentCulture);
            litInspectedMeta.Text = string.Format(CultureInfo.CurrentCulture,
                "of {0} bus{1} in service", buses, buses == 1 ? "" : "es");
            lblUnroadworthy.Text = unroadworthy.ToString(CultureInfo.CurrentCulture);
            lblDegraded.Text = degraded.ToString(CultureInfo.CurrentCulture);
            lblOverdue.Text = (buses - inspectedRecently).ToString(CultureInfo.CurrentCulture);
        }

        // ------------------------------------------------------------------
        //  HISTORY
        // ------------------------------------------------------------------

        private void LoadBusFilter()
        {
            ddlBusFilter.Items.Clear();
            ddlBusFilter.Items.Add(new ListItem("All buses", string.Empty));

            DataTable buses = Query("SELECT BusID, BusNumber FROM Buses ORDER BY BusNumber");
            foreach (DataRow row in buses.Rows)
                ddlBusFilter.Items.Add(new ListItem(Convert.ToString(row["BusNumber"]), Convert.ToString(row["BusID"])));
        }

        protected void ddlBusFilter_SelectedIndexChanged(object sender, EventArgs e)
        {
            try { LoadHistory(); }
            catch (SqlException) { ShowMessage("The inspection history could not be loaded."); }
        }

        private void LoadHistory()
        {
            string query = @"
                SELECT TOP (100)
                       m.MaintenanceID, m.MaintenanceDate, b.BusNumber,
                       m.ConditionRating, m.Description,
                       " + MaintenanceChecklist.FailedItemsSql + @" AS FailedItems,
                       (SELECT COUNT(*) FROM ChecklistResults c
                         WHERE c.MaintenanceID = m.MaintenanceID) AS ChecklistCount
                FROM   Maintenance m
                       INNER JOIN Buses b ON b.BusID = m.BusID
                WHERE  m.MaintenanceType = @Inspection
                  AND  (@BusID IS NULL OR m.BusID = @BusID)
                ORDER BY m.MaintenanceDate DESC, m.MaintenanceID DESC";

            int busId;
            object busParam = int.TryParse(ddlBusFilter.SelectedValue, out busId) ? (object)busId : DBNull.Value;

            DataTable table = Query(query, cmd =>
                cmd.Parameters.Add("@BusID", SqlDbType.Int).Value = busParam);

            gvHistory.DataSource = table;
            gvHistory.DataBind();
        }

        // ------------------------------------------------------------------
        //  CHECKLIST DETAIL
        // ------------------------------------------------------------------

        protected void Inspection_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "ViewInspection") return;

            int maintenanceId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out maintenanceId)) return;

            try { ShowDetail(maintenanceId); }
            catch (SqlException) { ShowMessage("That inspection could not be opened."); }
        }

        private void ShowDetail(int maintenanceId)
        {
            DataTable header = Query(@"
                SELECT m.MaintenanceDate, m.ConditionRating, m.Description, b.BusNumber
                FROM   Maintenance m
                       INNER JOIN Buses b ON b.BusID = m.BusID
                WHERE  m.MaintenanceID = @ID AND m.MaintenanceType = @Inspection",
                cmd => cmd.Parameters.Add("@ID", SqlDbType.Int).Value = maintenanceId);

            if (header.Rows.Count == 0)
            {
                ShowMessage("That inspection no longer exists.");
                pnlDetail.Visible = false;
                return;
            }

            DataRow row = header.Rows[0];
            List<ChecklistResult> results = MaintenanceChecklist.LoadResults(ConnectionString, maintenanceId);

            int failed = results.Count(r => r.Result == MaintenanceChecklist.ResultFail);
            int passed = results.Count(r => r.Result == MaintenanceChecklist.ResultPass);

            litDetailTitle.Text = HttpUtility.HtmlEncode(string.Format(CultureInfo.CurrentCulture,
                "Bus {0} - inspected {1:dd MMM yyyy}",
                row["BusNumber"], Convert.ToDateTime(row["MaintenanceDate"])));

            litDetailRating.Text = MaintenanceView.ConditionPill(row["ConditionRating"]);
            litDetailSummary.Text = results.Count == 0
                ? string.Empty
                : HttpUtility.HtmlEncode(string.Format(CultureInfo.CurrentCulture,
                    "{0} passed, {1} failed, {2} not applicable",
                    passed, failed, results.Count - passed - failed));

            string notes = Convert.ToString(row["Description"]);
            litDetailNotes.Text = string.IsNullOrWhiteSpace(notes)
                ? string.Empty
                : "<p class=\"detail-notes\">" + HttpUtility.HtmlEncode(notes) + "</p>";

            // Failures first: that is what the administrator opened this to see.
            gvChecklist.DataSource = results
                .OrderBy(r => r.Result == MaintenanceChecklist.ResultFail ? 0 : 1)
                .ToList();
            gvChecklist.DataBind();

            pnlDetail.Visible = true;
        }

        protected void btnCloseDetail_Click(object sender, EventArgs e)
        {
            pnlDetail.Visible = false;
        }

        // ------------------------------------------------------------------
        //  PRESENTATION HELPERS (called from the markup)
        // ------------------------------------------------------------------

        protected string ConditionCell(object rating, object maintenanceId)
        {
            if (maintenanceId == null || maintenanceId == DBNull.Value)
                return "<span class=\"pill pill-muted\">Never inspected</span>";
            return MaintenanceView.ConditionPill(rating);
        }

        protected string InspectedCell(object date)
        {
            if (date == null || date == DBNull.Value)
                return "<span class=\"muted-cell\">&mdash;</span>";

            DateTime when = Convert.ToDateTime(date).Date;
            int days = (DateTime.Today - when).Days;
            string ago = days <= 0 ? "today"
                       : days == 1 ? "yesterday"
                       : days + " days ago";

            string css = days > InspectionIntervalDays ? "pill pill-warn" : "sub-line";
            return HttpUtility.HtmlEncode(when.ToString("dd MMM yyyy", CultureInfo.CurrentCulture))
                 + " <span class=\"" + css + "\">" + HttpUtility.HtmlEncode(ago) + "</span>";
        }

        // ------------------------------------------------------------------

        private DataTable Query(string sql, Action<SqlCommand> addParameters = null)
        {
            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(sql, con))
            using (var adapter = new SqlDataAdapter(cmd))
            {
                cmd.Parameters.Add("@Inspection", SqlDbType.VarChar, 100).Value = MaintenanceChecklist.InspectionType;
                if (addParameters != null) addParameters(cmd);

                var table = new DataTable();
                adapter.Fill(table);
                return table;
            }
        }

        private void ShowMessage(string message)
        {
            lblMessage.Text = HttpUtility.HtmlEncode(message);
            lblMessage.Visible = !string.IsNullOrEmpty(message);
        }
    }
}
