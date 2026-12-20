using System;
using System.Data;
using System.Globalization;
using System.Web.UI;
using System.Web.UI.WebControls;
using ForteBusDepot.Web;

namespace ForteBusDepot.Web.MasterPages
{
    /// <summary>
    /// The System Administrator's view of every issue a driver has reported.
    ///
    /// WHY THE ADMINISTRATOR SEES THEM
    /// -------------------------------
    /// A Delay, an Accident and an "Other" report used to surface only in a read-only
    /// list at the bottom of Driver Performance. Spec 1.2 merged the Depot Manager into
    /// the System Administrator, so this page gives that actor one place to see every
    /// report, mechanical ones included, so it is clear when a bus is off the road.
    ///
    /// OPERATIONS PASS (October 2026) - VIEW ONLY
    /// ------------------------------------------
    /// The group decided that the System Administrator must not pick up or resolve
    /// mechanical driver issues. Those belong to Maintenance Staff
    /// (MaintenanceStaffPages/DriverReports.aspx).
    ///
    /// NOVEMBER 2026 - OPERATIONAL REPORTS ARE RESOLVED HERE
    /// ----------------------------------------------------
    /// The October change left Delay, Accident and Other reports with nobody able to
    /// act on them: Maintenance Staff only see Breakdown and Fuel Problem, so those
    /// three stayed Open for ever and the driver never heard back. The group decided
    /// that the System Administrator picks up, resolves and reopens these three types
    /// only. Mechanical reports remain view-only on this page.
    ///
    /// The restriction is enforced twice: the buttons are rendered only on operational
    /// rows, and every action passes DriverReportService.OperationalTypes, which the
    /// service adds to the UPDATE's WHERE clause. A crafted postback naming a
    /// breakdown report therefore changes nothing.
    /// </summary>
    public partial class IssueReports : Page
    {
        /// <summary>The administrator acts on these three report types and no others.</summary>
        private static string[] OwnedTypes
        {
            get { return DriverReportService.OperationalTypes; }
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
                DataTable table = DriverReportService.GetQueue(DisplayedTypes(),
                                                               ddlStatusFilter.SelectedValue);

                gvReports.DataSource = table;
                gvReports.DataBind();

                litResultCount.Text = table.Rows.Count == 1
                    ? "1 report"
                    : string.Format(CultureInfo.CurrentCulture, "{0} reports", table.Rows.Count);
            }
            catch (System.Data.SqlClient.SqlException)
            {
                ShowMessage("The report list could not be loaded. Check that " +
                            "02e_Sprint2_ReportResolution.sql has been run.", false);
                litResultCount.Text = string.Empty;
            }
        }

        /// <summary>The report types the type filter asks to see.</summary>
        private string[] DisplayedTypes()
        {
            switch (ddlTypeFilter.SelectedValue)
            {
                case "MECHANICAL":
                    return DriverReportService.MechanicalTypes;
                case "OPERATIONAL":
                    return DriverReportService.OperationalTypes;
                default:
                    return null;   // everything
            }
        }

        protected void ddlStatusFilter_Changed(object sender, EventArgs e)
        {
            CancelResolve();
            LoadReports();
        }

        // ------------------------------------------------------------------
        //  ROW ACTIONS (Delay, Accident and Other only)
        // ------------------------------------------------------------------

        protected void gvReports_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            int reportId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out reportId)) return;

            string message;
            bool ok;

            try
            {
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
            catch (System.Data.SqlClient.SqlException)
            {
                ShowMessage("The report could not be updated. Please try again.", false);
            }
        }

        /// <summary>
        /// Opens the resolution panel for one report, with the row's type and driver
        /// echoed so the person typing the note can see which report they are closing.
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

            try
            {
                string message;
                bool ok = DriverReportService.Resolve(reportId, txtResolutionNotes.Text, userId,
                                                      OwnedTypes, out message);

                ShowMessage(message, ok);

                // An empty note is a correction, not a failure: the panel stays open so
                // the note can be typed without finding the row again.
                if (ok) CancelResolve();
            }
            catch (System.Data.SqlClient.SqlException)
            {
                ShowMessage("The report could not be resolved. Please try again.", false);
            }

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
                                  reportId,
                                  System.Web.HttpUtility.HtmlDecode(type),
                                  System.Web.HttpUtility.HtmlDecode(driver)));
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
            if (string.IsNullOrEmpty(message)) { pnlSuccess.Visible = false; return; }

            lblMessage.Text = message;
            pnlSuccess.CssClass = success ? "msg-success" : "msg-warn";
            pnlSuccess.Visible = true;
        }
    }
}
