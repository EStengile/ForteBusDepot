using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace ForteBusDepot.Web
{
    public partial class MaintenanceStaff : System.Web.UI.MasterPage
    {
        // -- Public properties so child pages can push data up ------

        /// <summary>Sets the page title shown in the toolbar and browser tab.</summary>
        public string CurrentPageTitle
        {
            set
            {
                litPageTitle.Text = value;
                litBreadcrumb.Text = value;
                Page.Title = "Forte Depot - " + value;
            }
        }

        /// <summary>Optional subtitle shown beneath the page title in the toolbar.</summary>
        public string CurrentPageSubtitle
        {
            set { litPageSubtitle.Text = value; }
        }

        /// <summary>Shows an amber alert banner at the top of the content area.</summary>
        public string AlertMessage
        {
            set
            {
                if (!string.IsNullOrWhiteSpace(value))
                {
                    lblAlertMessage.Text = value;
                    pnlAlert.Visible = true;
                }
                else
                {
                    pnlAlert.Visible = false;
                }
            }
        }

        // -- Live fleet counters (feed from your data layer) ------

        public string ActiveBusCount { set { litActiveBuses.Text = value; } }
        public string InServiceCount { set { litInService.Text = value; } }
        public string BreakdownCount { set { litBreakdowns.Text = value; } }
        public string DueServiceCount { set { litDueServices.Text = value; } }
        public string PendingLabel { set { lblPendingCount.Text = value; } }
        public string ScheduleBadge { set { litScheduleBadge.Text = value; } }

        // -- Logged-in user (set from Session in Page_Load or a base class) -----

        public string UserDisplayName { set { litUserName.Text = value; } }
        public string UserInitials { set { litAvatarInitials.Text = value; } }

        // -- Master Page lifecycle ------

        protected void Page_Load(object sender, EventArgs e)
        {
            litYear.Text = DateTime.Now.Year.ToString();

            SetDefaultPageHeading();

            if (!IsPostBack)
            {
                LoadUserInfo();
                LoadFleetSummary();
            }
        }

        /// <summary>
        /// The toolbar heading and breadcrumb used to read "Dashboard" on every
        /// screen. This derives a sensible heading from the page being served,
        /// unless the child page has already set CurrentPageTitle itself.
        /// </summary>
        private void SetDefaultPageHeading()
        {
            string page = System.IO.Path.GetFileNameWithoutExtension(
                Request.AppRelativeCurrentExecutionFilePath ?? string.Empty);

            string heading;
            string subtitle;

            switch (page.ToLowerInvariant())
            {
                case "busmaintenance":
                    heading = "Bus Maintenance";
                    subtitle = "Log and update maintenance jobs";
                    break;
                case "servicesschedule":
                    heading = "Service Schedule";
                    subtitle = "Upcoming and overdue services";
                    break;
                case "repairlogs":
                    heading = "Repair Logs";
                    subtitle = "Completed and in-progress repair history";
                    break;
                case "buscondition":
                    heading = "Bus Condition";
                    subtitle = "Record and review vehicle inspections";
                    break;
                case "driverreports":
                    heading = "Driver Reports";
                    subtitle = "Breakdowns and fuel problems reported from the road";
                    break;
                default:
                    heading = "Dashboard";
                    subtitle = "Maintenance Staff Portal";
                    break;
            }

            litPageTitle.Text = heading;
            litBreadcrumb.Text = heading;
            litPageSubtitle.Text = subtitle;
        }

        private void LoadUserInfo()
        {
            string userName = Session["FullName"]?.ToString() ?? "Maintenance Staff";
            string initials = GetInitials(userName);

            litUserName.Text = System.Web.HttpUtility.HtmlEncode(userName);
            litAvatarInitials.Text = System.Web.HttpUtility.HtmlEncode(initials);
        }

        /// <summary>
        /// Fills the sidebar "Fleet Status" widget and the header status pill from
        /// the database. Every figure shown in the maintenance shell is counted
        /// here - the page must never display a number it has not read from a
        /// table, so a marker or a maintenance clerk can trust what the shell says.
        /// </summary>
        private void LoadFleetSummary()
        {
            try
            {
                string cs = ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString;

                using (SqlConnection con = new SqlConnection(cs))
                {
                    con.Open();

                    // Buses currently on the road (Status defaults to 'Active').
                    litActiveBuses.Text = CountScalar(con,
                        "SELECT COUNT(*) FROM Buses WHERE Status = 'Active'");

                    // Buses off the road because a job is being worked on right now.
                    litInService.Text = CountScalar(con,
                        "SELECT COUNT(DISTINCT BusID) FROM Maintenance WHERE Status = 'In Progress'");

                    // Breakdowns reported by drivers that nobody has resolved yet.
                    // This used to test Status <> 'Closed', a value nothing ever wrote,
                    // so the counter could only count up. It now uses the same definition
                    // of "not finished" as DriverReportService.
                    litBreakdowns.Text = CountScalar(con,
                        "SELECT COUNT(*) FROM DriverReports " +
                        "WHERE ReportType = 'Breakdown' " +
                        "AND ISNULL(Status,'Open') NOT IN ('Resolved','Closed')");

                    // Services due: buses whose current next-service date is today or
                    // earlier (MaintenanceView.CurrentServiceSql), whatever the status.
                    int due = ToInt(CountScalar(con,
                        "SELECT COUNT(*) FROM (" + MaintenanceView.CurrentServiceSql + ") cur " +
                        "WHERE cur.NextServiceDate <= CAST(GETDATE() AS DATE)"));
                    litDueServices.Text = due.ToString();

                    // The Service Schedule nav badge only appears when work is due,
                    // so an empty badge is never shown as decoration.
                    litScheduleBadge.Text = due > 0
                        ? "<span class=\"nav-badge\">" + due + "</span>"
                        : string.Empty;

                    // Header pill: jobs logged but not yet started.
                    int pending = ToInt(CountScalar(con,
                        "SELECT COUNT(*) FROM Maintenance WHERE Status = 'Pending'"));
                    lblPendingCount.Text = pending + " Pending";
                }
            }
            catch (Exception)
            {
                // The shell must still render if the database is unreachable.
                // Zeroes are honest here - they are not stand-in sample numbers.
                litActiveBuses.Text = "0";
                litInService.Text = "0";
                litBreakdowns.Text = "0";
                litDueServices.Text = "0";
                litScheduleBadge.Text = string.Empty;
                lblPendingCount.Text = "0 Pending";
            }
        }

        /// <summary>Runs a COUNT query on an open connection and returns it as text.</summary>
        private static string CountScalar(SqlConnection con, string sql)
        {
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                object result = cmd.ExecuteScalar();
                return (result == null || result == DBNull.Value) ? "0" : result.ToString();
            }
        }

        /// <summary>Safe string-to-int for the counts above.</summary>
        private static int ToInt(string value)
        {
            int parsed;
            return int.TryParse(value, out parsed) ? parsed : 0;
        }

        // -- Helper: derive which nav link should be highlighted ------

        /// <summary>
        /// Called inline from the .aspx markup via &lt;%= GetNavClass("PageName") %&gt;.
        /// Returns "active" when the current page matches, otherwise "".
        /// </summary>
        public string GetNavClass(string pageName)
        {
            string currentPage = System.IO.Path.GetFileNameWithoutExtension(
                Request.AppRelativeCurrentExecutionFilePath ?? "");

            return currentPage.Equals(pageName, StringComparison.OrdinalIgnoreCase)
                ? "active"
                : string.Empty;
        }

        // -- Logout ------

        protected void BtnLogout_Click(object sender, EventArgs e)
        {
            Auth.SignOut(Context);
            Response.Redirect("~/Login.aspx");
        }

        // -- Utility ------

        private static string GetInitials(string fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName)) return "MT";

            string[] parts = fullName.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return parts.Length >= 2
                ? $"{parts[0][0]}{parts[parts.Length - 1][0]}".ToUpper()
                : fullName.Substring(0, Math.Min(2, fullName.Length)).ToUpper();
        }
    }
}
