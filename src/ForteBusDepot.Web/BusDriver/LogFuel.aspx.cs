using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using ForteBusDepot.Web;

namespace ForteBusDepot.Web.MasterPages
{
    /// <summary>
    /// Log Fuel (Bus Driver).
    ///
    /// OPERATIONS PASS (October 2026)
    /// ------------------------------
    /// Fuel used to be typed in by the administrator from slips handed in later. The
    /// driver is the one at the pump, so the driver now captures the fill here, and it
    /// appears on the administrator's Fuel Reports at once.
    ///
    /// What the driver does NOT type (Addendum A section A1, derive don't ask):
    ///   * the bus - taken from the trip the fill belongs to;
    ///   * the date - today;
    ///   * who recorded it - the signed-in user.
    ///
    /// Every fill goes through FuelVerification.Check in the same transaction as the
    /// insert. A clean fill is saved as Verified; one that fails a check is saved as
    /// Flagged with the reasons, for the administrator to approve or reject. Either
    /// way the driver is told the outcome straight away and can see it in the history.
    ///
    /// A driver can only log fuel against their OWN trip: the bus is re-read from the
    /// database with the driver's ID in the WHERE clause, so a posted ScheduleID cannot
    /// charge fuel to another driver's bus.
    ///
    /// Prerequisite: 04_Sprint3_OperationsPass.sql.
    /// </summary>
    public partial class LogFuel : Page
    {
        /// <summary>How far back a trip may be to log a fill against it.</summary>
        private const int TripLookbackDays = 7;

        private int _driverId;
        private int _userId;

        private static string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["DriverID"] == null || Session["UserID"] == null ||
                !int.TryParse(Convert.ToString(Session["DriverID"]), out _driverId) ||
                !int.TryParse(Convert.ToString(Session["UserID"]), out _userId))
            {
                Response.Redirect("~/Login.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            if (IsPostBack) return;

            try
            {
                LoadTrips();
                ShowTripFacts();
                LoadMyFuel();
            }
            catch (SqlException)
            {
                ShowMessage("Your trips could not be loaded. Check that 04_Sprint3_OperationsPass.sql has been run.", false);
            }
        }

        // ------------------------------------------------------------------
        //  TRIP AND BUS
        // ------------------------------------------------------------------

        /// <summary>
        /// The driver's trips from the last week, the running trip first, then the
        /// most recent. The first one is pre-selected - usually the trip they are on.
        /// </summary>
        private void LoadTrips()
        {
            const string query = @"
                SELECT s.ScheduleID,
                       r.RouteName + ' - '
                         + FORMAT(s.DepartureDate, 'ddd dd MMM') + ', '
                         + FORMAT(CAST(s.DepartureTime AS DATETIME), 'HH:mm')
                         + ' - bus ' + b.BusNumber
                         + CASE WHEN ISNULL(s.Status,'Scheduled') = 'InProgress' THEN ' (on the road)' ELSE '' END
                         AS DisplayText
                FROM   Schedules s
                       INNER JOIN Routes r ON r.RouteID = s.RouteID
                       INNER JOIN Buses  b ON b.BusID   = s.BusID
                WHERE  s.DriverID = @DriverID
                  AND  ISNULL(s.Status, 'Scheduled') <> 'Cancelled'
                  AND  s.DepartureDate BETWEEN DATEADD(DAY, -@Days, CAST(GETDATE() AS DATE)) AND CAST(GETDATE() AS DATE)
                ORDER BY CASE WHEN ISNULL(s.Status,'Scheduled') = 'InProgress' THEN 0 ELSE 1 END,
                         s.DepartureDate DESC, s.DepartureTime DESC";

            ddlTrip.Items.Clear();

            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.Add("@DriverID", SqlDbType.Int).Value = _driverId;
                cmd.Parameters.Add("@Days", SqlDbType.Int).Value = TripLookbackDays;
                con.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                        ddlTrip.Items.Add(new ListItem(
                            Convert.ToString(reader["DisplayText"]),
                            Convert.ToString(reader["ScheduleID"])));
                }
            }

            if (ddlTrip.Items.Count == 0)
            {
                ddlTrip.Items.Add(new ListItem("No trips in the last " + TripLookbackDays + " days", string.Empty));
                btnSave.Enabled = false;
                ShowMessage("A fill is logged against one of your trips, and you have none in the last "
                            + TripLookbackDays + " days. Ask the depot to log it.", false);
            }
        }

        protected void ddlTrip_SelectedIndexChanged(object sender, EventArgs e)
        {
            try { ShowTripFacts(); }
            catch (SqlException) { ShowMessage("The bus for that trip could not be read.", false); }
        }

        /// <summary>Shows the bus and its last odometer reading for the selected trip.</summary>
        private void ShowTripFacts()
        {
            litBus.Text = "&mdash;";
            litLastOdometer.Text = "&mdash;";

            int busId;
            string busNumber;
            if (!TryGetTripBus(out busId, out busNumber)) return;

            litBus.Text = HttpUtility.HtmlEncode(busNumber);

            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(@"
                SELECT MAX(OdometerReading) FROM FuelLogs
                WHERE  BusID = @BusID AND OdometerReading IS NOT NULL
                  AND  VerificationStatus <> 'Rejected'", con))
            {
                cmd.Parameters.Add("@BusID", SqlDbType.Int).Value = busId;
                con.Open();
                object value = cmd.ExecuteScalar();
                litLastOdometer.Text = value == null || value == DBNull.Value
                    ? "None recorded yet"
                    : HttpUtility.HtmlEncode(Convert.ToDecimal(value).ToString("N0", CultureInfo.CurrentCulture) + " km");
            }
        }

        /// <summary>
        /// The bus on the selected trip - only if the trip is this driver's. This is the
        /// security check, not just a convenience.
        /// </summary>
        private bool TryGetTripBus(out int busId, out string busNumber)
        {
            busId = 0;
            busNumber = null;

            int scheduleId;
            if (!int.TryParse(ddlTrip.SelectedValue, out scheduleId)) return false;

            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(@"
                SELECT s.BusID, b.BusNumber
                FROM   Schedules s
                       INNER JOIN Buses b ON b.BusID = s.BusID
                WHERE  s.ScheduleID = @ID AND s.DriverID = @DriverID", con))
            {
                cmd.Parameters.Add("@ID", SqlDbType.Int).Value = scheduleId;
                cmd.Parameters.Add("@DriverID", SqlDbType.Int).Value = _driverId;
                con.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read()) return false;
                    busId = Convert.ToInt32(reader["BusID"]);
                    busNumber = Convert.ToString(reader["BusNumber"]);
                    return true;
                }
            }
        }

        // ------------------------------------------------------------------
        //  SAVE
        // ------------------------------------------------------------------

        protected void btnSave_Click(object sender, EventArgs e)
        {
            // --- validation (spec 1.5) ------------------------------------
            int scheduleId;
            if (!int.TryParse(ddlTrip.SelectedValue, out scheduleId))
            {
                ShowMessage("Choose the trip this fill belongs to.", false);
                return;
            }

            decimal litres, cost, odometer;
            if (!TryParseAmount(txtLitres.Text, out litres) || litres <= 0m)
            {
                ShowMessage("Enter the litres filled, for example 180.", false);
                return;
            }

            if (!TryParseAmount(txtCost.Text, out cost) || cost <= 0m)
            {
                ShowMessage("Enter the total cost from the slip, for example 4150.00.", false);
                return;
            }

            if (!TryParseAmount(txtOdometer.Text, out odometer) || odometer <= 0m)
            {
                ShowMessage("Enter the odometer reading in kilometres.", false);
                return;
            }

            string receipt = txtReceipt.Text.Trim();
            if (receipt.Length > 30) receipt = receipt.Substring(0, 30);

            try
            {
                int busId;
                string busNumber;
                if (!TryGetTripBus(out busId, out busNumber))
                {
                    ShowMessage("That trip is not one of yours. Choose your trip from the list.", false);
                    return;
                }

                List<string> findings;

                using (var con = new SqlConnection(ConnectionString))
                {
                    con.Open();
                    using (SqlTransaction tx = con.BeginTransaction(IsolationLevel.Serializable))
                    {
                        // Checked inside the transaction, so two fills posted at the same
                        // moment cannot both pass the duplicate check.
                        findings = FuelVerification.Check(con, tx, busId, litres, cost, odometer,
                                                          receipt, DateTime.Today);

                        const string insert = @"
                            INSERT INTO FuelLogs
                                   (BusID, LitresFilled, FuelCost, FuelDate, RecordedBy, OdometerReading,
                                    ScheduleID, ReceiptNumber, VerificationStatus, VerificationNotes)
                            VALUES (@BusID, @Litres, @Cost, CAST(GETDATE() AS DATE), @RecordedBy, @Odometer,
                                    @ScheduleID, @Receipt, @Status, @Notes)";

                        using (var cmd = new SqlCommand(insert, con, tx))
                        {
                            cmd.Parameters.Add("@BusID", SqlDbType.Int).Value = busId;
                            cmd.Parameters.Add("@Litres", SqlDbType.Decimal).Value = litres;
                            cmd.Parameters["@Litres"].Precision = 10; cmd.Parameters["@Litres"].Scale = 2;
                            cmd.Parameters.Add("@Cost", SqlDbType.Decimal).Value = cost;
                            cmd.Parameters["@Cost"].Precision = 10; cmd.Parameters["@Cost"].Scale = 2;
                            cmd.Parameters.Add("@RecordedBy", SqlDbType.Int).Value = _userId;
                            cmd.Parameters.Add("@Odometer", SqlDbType.Decimal).Value = odometer;
                            cmd.Parameters["@Odometer"].Precision = 10; cmd.Parameters["@Odometer"].Scale = 2;
                            cmd.Parameters.Add("@ScheduleID", SqlDbType.Int).Value = scheduleId;
                            cmd.Parameters.Add("@Receipt", SqlDbType.VarChar, 30).Value =
                                receipt.Length == 0 ? (object)DBNull.Value : receipt;
                            cmd.Parameters.Add("@Status", SqlDbType.VarChar, 20).Value =
                                findings.Count == 0 ? FuelVerification.StatusVerified : FuelVerification.StatusFlagged;
                            cmd.Parameters.Add("@Notes", SqlDbType.VarChar, 500).Value =
                                findings.Count == 0 ? (object)DBNull.Value : FuelVerification.JoinFindings(findings);

                            cmd.ExecuteNonQuery();
                        }

                        tx.Commit();
                    }
                }

                AuditLog.Write(string.Format(CultureInfo.InvariantCulture,
                    "Driver logged fuel for bus {0}: {1:N2} L, R {2:N2} - {3}",
                    busNumber, litres, cost, findings.Count == 0 ? "verified" : "flagged for review"));

                if (findings.Count == 0)
                    ShowMessage("Fuel fill saved and verified. Thank you.", true);
                else
                    ShowMessage("Fuel fill saved. The depot will review it because: "
                                + string.Join(" ", findings), false, true);

                txtLitres.Text = txtCost.Text = txtOdometer.Text = txtReceipt.Text = string.Empty;
                ShowTripFacts();
                LoadMyFuel();
            }
            catch (SqlException)
            {
                ShowMessage("The fill could not be saved. Nothing was recorded - please try again.", false);
            }
        }

        // ------------------------------------------------------------------
        //  HISTORY
        // ------------------------------------------------------------------

        private void LoadMyFuel()
        {
            const string query = @"
                SELECT TOP (20)
                       f.FuelDate, b.BusNumber, f.LitresFilled, f.FuelCost, f.OdometerReading,
                       f.VerificationStatus, f.VerificationNotes, f.ReviewNote
                FROM   FuelLogs f
                       INNER JOIN Buses b ON b.BusID = f.BusID
                WHERE  f.RecordedBy = @UserID
                ORDER BY f.FuelDate DESC, f.FuelLogID DESC";

            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(query, con))
            using (var adapter = new SqlDataAdapter(cmd))
            {
                cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = _userId;

                var table = new DataTable();
                adapter.Fill(table);

                gvMyFuel.DataSource = table;
                gvMyFuel.DataBind();

                int flagged = 0;
                foreach (DataRow row in table.Rows)
                    if (Convert.ToString(row["VerificationStatus"]) == FuelVerification.StatusFlagged) flagged++;

                litFuelCount.Text = table.Rows.Count == 0
                    ? "nothing logged yet"
                    : string.Format(CultureInfo.CurrentCulture, "{0} fill{1}, {2} waiting for review",
                        table.Rows.Count, table.Rows.Count == 1 ? "" : "s", flagged);
            }
        }

        /// <summary>The status pill plus the reason (flagged) or the depot's note (reviewed).</summary>
        protected string OutcomeCell(object status, object findings, object reviewNote)
        {
            string html = FuelVerification.StatusPill(status);
            string note = Convert.ToString(reviewNote);
            if (string.IsNullOrWhiteSpace(note) && Convert.ToString(status) == FuelVerification.StatusFlagged)
                note = Convert.ToString(findings).Replace(" | ", " ");

            if (!string.IsNullOrWhiteSpace(note))
                html += "<span class=\"outcome-note\">" + HttpUtility.HtmlEncode(note) + "</span>";

            return html;
        }

        // ------------------------------------------------------------------

        /// <summary>
        /// Accepts a dot or a comma as the decimal separator, whatever the server's
        /// regional settings (same defect as Manage Routes / Bus Maintenance). A comma
        /// with no dot is a decimal comma ("4150,50"); with a dot it is a thousands
        /// separator ("4,150.50").
        /// </summary>
        private static bool TryParseAmount(string text, out decimal value)
        {
            value = 0m;
            if (string.IsNullOrWhiteSpace(text)) return false;

            text = text.Trim().Replace(" ", string.Empty).Replace(" ", string.Empty)
                       .Replace("R", string.Empty).Replace("r", string.Empty);

            text = text.IndexOf('.') < 0 ? text.Replace(',', '.') : text.Replace(",", string.Empty);

            return decimal.TryParse(text, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
                                    CultureInfo.InvariantCulture, out value);
        }

        private void ShowMessage(string message, bool success, bool caution = false)
        {
            lblMessage.ForeColor = success ? System.Drawing.Color.FromArgb(110, 231, 160)
                                 : caution ? System.Drawing.Color.FromArgb(232, 184, 75)
                                 : System.Drawing.Color.FromArgb(248, 113, 113);
            lblMessage.Text = HttpUtility.HtmlEncode(message);
        }
    }
}
