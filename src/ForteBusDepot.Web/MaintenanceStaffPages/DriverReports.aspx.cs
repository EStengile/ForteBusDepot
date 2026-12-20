using System;
using System.Data;
using System.Globalization;
using System.Web.UI;
using System.Web.UI.WebControls;
using ForteBusDepot.Web;

namespace ForteBusDepot.Web.MasterPages
{
    /// <summary>
    /// The mechanical issue queue - the screen that was missing.
    ///
    /// THE GAP THIS FILLS
    /// ------------------
    /// BusDriver/ReportIssue.aspx wrote a row into dbo.DriverReports and nothing in the
    /// solution ever updated it. The maintenance dashboard showed the ten most recent
    /// rows where ReportType = 'Breakdown', read-only, and the other four report types
    /// were captured and never shown to maintenance staff at all. There was no way to
    /// mark anything as dealt with, so the shell's Breakdowns counter could only count
    /// up and the driver was never told what happened.
    ///
    /// SCOPE OF THIS QUEUE
    /// Breakdown and Fuel Problem - the two types a workshop can act on. Delay, Accident
    /// and Other are operational and belong to the System Administrator (the depot
    /// manager after the spec 1.2 consolidation), on DepotManager/IssueReports.aspx.
    /// The split is enforced in the WHERE clause of every UPDATE, not only in the markup:
    /// see DriverReportService.Execute.
    ///
    /// Both queues are the same three actions over the same table through the same
    /// service. One service, two entry points - the argument already used for
    /// TicketService in register D-09.
    /// </summary>
    public partial class DriverReports : Page
    {
        /// <summary>Maintenance staff own these two report types and no others.</summary>
        private static string[] OwnedTypes
        {
            get { return DriverReportService.MechanicalTypes; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack) LoadReports();
        }

        // ------------------------------------------------------------------
        //  LOAD
        // ------------------------------------------------------------------

        private void LoadReports()
        {
            try
            {
                DataTable table = DriverReportService.GetQueue(OwnedTypes, ddlStatusFilter.SelectedValue);

                gvReports.DataSource = table;
                gvReports.DataBind();

                litResultCount.Text = table.Rows.Count == 1
                    ? "1 report"
                    : string.Format(CultureInfo.CurrentCulture, "{0} reports", table.Rows.Count);
            }
            catch (System.Data.SqlClient.SqlException)
            {
                // Spec 1.5 - a message, never a yellow screen.
                ShowMessage("The report list could not be loaded. Check that " +
                            "02e_Sprint2_ReportResolution.sql has been run.", false);
                litResultCount.Text = string.Empty;
            }
        }

        protected void ddlStatusFilter_Changed(object sender, EventArgs e)
        {
            CancelResolve();
            LoadReports();
        }

        // ------------------------------------------------------------------
        //  ROW ACTIONS
        // ------------------------------------------------------------------

        protected void gvReports_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            int reportId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out reportId)) return;

            string message;
            bool ok;

            switch (e.CommandName)
            {
                case "Acknowledge":
                    ok = DriverReportService.Acknowledge(reportId, OwnedTypes, out message);
                    ShowMessage(message, ok);
                    LoadReports();
                    break;

                case "Reopen":
                    ok = DriverReportService.Reopen(reportId, OwnedTypes, out message);
                    ShowMessage(message, ok);
                    LoadReports();
                    break;

                case "StartResolve":
                    StartResolve(reportId);
                    break;
            }
        }

        /// <summary>
        /// Opens the resolution panel for one report. The row's own text is echoed into
        /// the panel so the person typing the note can see which fault they are closing -
        /// the grid may have scrolled well out of view by then.
        /// </summary>
        private void StartResolve(int reportId)
        {
            hfResolveId.Value = reportId.ToString(CultureInfo.InvariantCulture);
            txtResolutionNotes.Text = string.Empty;
            litResolveSummary.Text = DescribeRow(reportId);
            pnlResolve.Visible = true;
        }

        protected void btnConfirmResolve_Click(object sender, EventArgs e)
        {
            int reportId;
            if (!int.TryParse(hfResolveId.Value, out reportId))
            { CancelResolve(); return; }

            int userId = CurrentUserId();
            if (userId <= 0)
            {
                ShowMessage("Your session has expired. Sign in again before resolving a report.", false);
                return;
            }

            string message;
            bool ok = DriverReportService.Resolve(reportId, txtResolutionNotes.Text, userId,
                                                  OwnedTypes, out message);

            ShowMessage(message, ok);

            // An empty note is a correction, not a failure - keep the panel open so the
            // note can be typed rather than making the person find the row again.
            if (ok) CancelResolve();

            LoadReports();
        }

        protected void btnCancelResolve_Click(object sender, EventArgs e)
        {
            CancelResolve();
        }

        private void CancelResolve()
        {
            pnlResolve.Visible = false;
            hfResolveId.Value = string.Empty;
            txtResolutionNotes.Text = string.Empty;
        }

        // ------------------------------------------------------------------
        //  HELPERS
        // ------------------------------------------------------------------

        /// <summary>Reads the row already bound to the grid - no second trip to the database.</summary>
        private string DescribeRow(int reportId)
        {
            foreach (GridViewRow row in gvReports.Rows)
            {
                if (Convert.ToInt32(gvReports.DataKeys[row.RowIndex].Value) != reportId) continue;

                string type = row.Cells.Count > 1 ? row.Cells[1].Text : string.Empty;
                string driver = row.Cells.Count > 2 ? row.Cells[2].Text : string.Empty;

                return System.Web.HttpUtility.HtmlEncode(
                    string.Format(CultureInfo.CurrentCulture, "Report #{0} - {1}, reported by {2}",
                                  reportId, type, driver));
            }

            return "Report #" + reportId.ToString(CultureInfo.InvariantCulture);
        }

        private int CurrentUserId()
        {
            int userId;
            object value = Session["UserID"];
            return value != null && int.TryParse(value.ToString(), out userId) ? userId : 0;
        }

        private void ShowMessage(string message, bool success)
        {
            if (string.IsNullOrEmpty(message)) { lblMessage.Visible = false; return; }

            lblMessage.Text = message;
            lblMessage.ForeColor = success
                ? System.Drawing.Color.FromArgb(46, 184, 122)
                : System.Drawing.Color.FromArgb(232, 184, 75);
            lblMessage.Visible = true;
        }
    }
}
