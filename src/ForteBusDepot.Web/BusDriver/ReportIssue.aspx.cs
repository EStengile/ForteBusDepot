using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web.UI;
using System.Web.UI.WebControls;
using ForteBusDepot.Web;

namespace ForteBusDepot.Web.MasterPages
{
    /// <summary>
    /// UC - Report an Issue (driver).
    ///
    /// WHAT CHANGED, AND WHY
    /// ---------------------
    /// This page was submit-only. A driver could file a report and then had no way to
    /// find out what became of it: the dashboard showed a "Pending Issues" count with
    /// nothing behind it, and the panel beside this form promised the report "appears on
    /// the depot's issue list" - which was not true, because no such list existed. The
    /// My Reported Issues table below the form is that answer, read through
    /// DriverReportService so the driver sees exactly the status the depot sees.
    ///
    /// The connection was also a page-level SqlConnection field opened and closed by
    /// hand in two methods; an exception between Open and Close left it open for the
    /// life of the request. Both methods now use their own `using` block.
    /// </summary>
    public partial class ReportIssue : Page
    {
        private int driverId;

        private static string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["DriverID"] == null)
            {
                Response.Redirect("~/Login.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            driverId = Convert.ToInt32(Session["DriverID"]);

            if (!IsPostBack)
            {
                LoadSchedules();
                LoadMyReports();
            }
        }

        // ------------------------------------------------------------------
        //  TRIP LIST
        // ------------------------------------------------------------------

        private void LoadSchedules()
        {
            // The trip list previously read "Route #7 - 2026-09-08 00:00:00 14:30:00",
            // which names no route and shows a time component the DATE column does not
            // carry. It now reads "Alice - East London Express - Tue 08 Sep, 14:30", so
            // the driver can recognise the trip they are reporting on.
            const string query = @"
                SELECT s.ScheduleID,
                       r.RouteName + ' - '
                         + FORMAT(s.DepartureDate, 'ddd dd MMM') + ', '
                         + FORMAT(CAST(s.DepartureTime AS DATETIME), 'HH:mm') AS DisplayText
                FROM   Schedules s
                       INNER JOIN Routes r ON s.RouteID = r.RouteID
                WHERE  s.DriverID = @DriverID
                ORDER BY s.DepartureDate DESC, s.DepartureTime DESC";

            ddlSchedule.Items.Clear();
            ddlSchedule.Items.Add(new ListItem("-- Select Trip --", string.Empty));

            try
            {
                using (var con = new SqlConnection(ConnectionString))
                using (var cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.Add("@DriverID", SqlDbType.Int).Value = driverId;
                    con.Open();

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                            ddlSchedule.Items.Add(new ListItem(
                                Convert.ToString(reader["DisplayText"]),
                                Convert.ToString(reader["ScheduleID"])));
                    }
                }
            }
            catch (SqlException)
            {
                // A trip is optional on this form, so an unreadable list must not stop
                // the driver reporting a fault.
                ShowMessage("Your trip list could not be loaded. You can still report " +
                            "the issue without selecting a trip.", false);
            }
        }

        // ------------------------------------------------------------------
        //  MY REPORTED ISSUES
        // ------------------------------------------------------------------

        /// <summary>
        /// The driver's own history: what they reported, where it got to, and the note
        /// the depot wrote when it was resolved.
        /// </summary>
        private void LoadMyReports()
        {
            try
            {
                DataTable table = DriverReportService.GetDriverHistory(driverId);

                gvMyReports.DataSource = table;
                gvMyReports.DataBind();

                int open = 0;
                foreach (DataRow row in table.Rows)
                    if (DriverReportService.IsUnresolved(row["Status"])) open++;

                litMyReportCount.Text = table.Rows.Count == 0
                    ? "nothing reported yet"
                    : string.Format(CultureInfo.CurrentCulture,
                        "{0} report{1}, {2} still open",
                        table.Rows.Count, table.Rows.Count == 1 ? string.Empty : "s", open);
            }
            catch (SqlException)
            {
                litMyReportCount.Text = "history unavailable";
            }
        }

        // ------------------------------------------------------------------
        //  SUBMIT
        // ------------------------------------------------------------------

        protected void btnSubmit_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(ddlIssueType.SelectedValue) ||
                string.IsNullOrWhiteSpace(txtDescription.Text))
            {
                ShowMessage("Please fill in all required fields.", false);
                return;
            }

            const string query = @"
                INSERT INTO DriverReports (DriverID, ScheduleID, ReportType, Description, Status)
                VALUES (@DriverID, @ScheduleID, @ReportType, @Description, @Status)";

            try
            {
                using (var con = new SqlConnection(ConnectionString))
                using (var cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.Add("@DriverID", SqlDbType.Int).Value = driverId;

                    // A trip is optional: a fault noticed in the yard belongs to no trip.
                    cmd.Parameters.Add("@ScheduleID", SqlDbType.Int).Value =
                        string.IsNullOrEmpty(ddlSchedule.SelectedValue)
                            ? (object)DBNull.Value
                            : Convert.ToInt32(ddlSchedule.SelectedValue);

                    cmd.Parameters.Add("@ReportType", SqlDbType.VarChar, 100).Value =
                        ddlIssueType.SelectedValue;
                    cmd.Parameters.Add("@Description", SqlDbType.VarChar, 500).Value =
                        txtDescription.Text.Trim();
                    cmd.Parameters.Add("@Status", SqlDbType.VarChar, 50).Value =
                        DriverReportService.StatusOpen;

                    con.Open();
                    cmd.ExecuteNonQuery();
                }

                AuditLog.Write("Driver reported an issue: " + ddlIssueType.SelectedValue);

                ddlIssueType.SelectedIndex = 0;
                txtDescription.Text = string.Empty;
                ddlSchedule.SelectedIndex = 0;

                LoadMyReports();

                ShowMessage("Issue reported. It is now on the depot's queue - " +
                            "watch this page for the status and the note when it is resolved.", true);
            }
            catch (SqlException)
            {
                ShowMessage("The report could not be sent. Nothing was saved - " +
                            "please try again, and phone the depot if the bus is not driveable.", false);
            }
        }

        private void ShowMessage(string message, bool success)
        {
            lblMessage.ForeColor = success ? System.Drawing.Color.Green : System.Drawing.Color.Red;
            lblMessage.Text = message;
        }
    }
}
