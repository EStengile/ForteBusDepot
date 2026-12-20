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
    /// UC2 - Manage Buses.
    ///
    /// CHANGE SPECIFICATION v1.0
    ///   1.5  Server-side validation: Capacity must parse as an int greater than zero;
    ///        YearManufactured must be four digits and not in the future; duplicate
    ///        BusNumber / RegistrationNumber produce a friendly message instead of a
    ///        yellow screen (the UNIQUE violation is caught by SQL error number).
    ///   1.7  Safe delete: a bus with dependent Schedules, FuelLogs or Maintenance rows
    ///        is NOT removed. It is soft-deleted by setting Status = 'Retired', which
    ///        preserves history and matches UC2 alternate flow A2. Only a bus with no
    ///        dependants at all is physically deleted.
    ///   4.3  DateAdded defaults to GETDATE() in the schema, so no form field asks for it.
    ///   4.4  A newly created bus is always 'Active'; the status dropdown only has meaning
    ///        while editing.
    /// </summary>
    public partial class ManageBuses : System.Web.UI.Page
    {
        /// <summary>Oldest plausible manufacture year - guards against typos like "19".</summary>
        private const int EarliestBusYear = 1950;

        private string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack) return;

            try { LoadBuses(); }
            catch (SqlException) { ShowMessage("The bus list could not be loaded.", false); }
        }

        private void LoadBuses()
        {
            const string query = @"
                SELECT BusID, BusNumber, RegistrationNumber, Capacity, Model,
                       YearManufactured, FuelType, Status, DateAdded
                FROM   Buses
                ORDER BY BusID DESC";

            using (var con = new SqlConnection(ConnectionString))
            using (var adapter = new SqlDataAdapter(query, con))
            {
                var table = new DataTable();
                adapter.Fill(table);
                gvBuses.DataSource = table;
                gvBuses.DataBind();
            }
        }

        // ------------------------------------------------------------------
        //  SAVE
        // ------------------------------------------------------------------

        protected void btnSave_Click(object sender, EventArgs e)
        {
            Page.Validate();
            if (!Page.IsValid) { ShowMessage("Please correct the highlighted fields.", false); return; }

            string busNumber = txtBusNumber.Text.Trim();
            string regNumber = txtRegNumber.Text.Trim();
            string model     = txtModel.Text.Trim();

            // ---------- Required fields ----------
            if (string.IsNullOrWhiteSpace(busNumber))
            { ShowMessage("Enter a bus number.", false); return; }

            if (string.IsNullOrWhiteSpace(regNumber))
            { ShowMessage("Enter a registration number.", false); return; }

            // ---------- Capacity: must be a positive whole number ----------
            int capacity;
            if (!int.TryParse(txtCapacity.Text.Trim(), NumberStyles.Integer, CultureInfo.CurrentCulture, out capacity))
            { ShowMessage("Capacity must be a whole number, for example 62.", false); return; }

            if (capacity <= 0)
            { ShowMessage("Capacity must be greater than zero.", false); return; }

            if (capacity > 200)
            { ShowMessage("Capacity looks incorrect. Enter a value of 200 or fewer seats.", false); return; }

            // ---------- Year: four digits, not in the future ----------
            int year;
            string yearText = txtYear.Text.Trim();
            if (yearText.Length != 4 ||
                !int.TryParse(yearText, NumberStyles.Integer, CultureInfo.CurrentCulture, out year))
            { ShowMessage("Year manufactured must be four digits, for example 2019.", false); return; }

            if (year < EarliestBusYear || year > DateTime.Today.Year)
            {
                ShowMessage(string.Format(CultureInfo.CurrentCulture,
                    "Year manufactured must be between {0} and {1}.", EarliestBusYear, DateTime.Today.Year), false);
                return;
            }

            bool isNew = string.IsNullOrWhiteSpace(hfBusID.Value);

            string query = isNew
                ? @"INSERT INTO Buses
                        (BusNumber, RegistrationNumber, Capacity, Model, YearManufactured, FuelType, Status)
                    VALUES
                        (@BusNumber, @Reg, @Cap, @Model, @Year, @Fuel, @Status)"
                : @"UPDATE Buses
                       SET BusNumber = @BusNumber, RegistrationNumber = @Reg, Capacity = @Cap,
                           Model = @Model, YearManufactured = @Year, FuelType = @Fuel, Status = @Status
                     WHERE BusID = @ID";

            try
            {
                using (var con = new SqlConnection(ConnectionString))
                using (var cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.Add("@BusNumber", SqlDbType.VarChar, 50).Value = busNumber;
                    cmd.Parameters.Add("@Reg", SqlDbType.VarChar, 50).Value = regNumber;
                    cmd.Parameters.Add("@Cap", SqlDbType.Int).Value = capacity;
                    cmd.Parameters.Add("@Model", SqlDbType.VarChar, 100).Value =
                        string.IsNullOrWhiteSpace(model) ? (object)DBNull.Value : model;
                    cmd.Parameters.Add("@Year", SqlDbType.Int).Value = year;
                    cmd.Parameters.Add("@Fuel", SqlDbType.VarChar, 50).Value = ddlFuel.SelectedValue;

                    // Spec 4.4 - creation uses the default status, not whatever the dropdown shows.
                    cmd.Parameters.Add("@Status", SqlDbType.VarChar, 50).Value =
                        isNew ? "Active" : ddlStatus.SelectedValue;

                    if (!isNew)
                        cmd.Parameters.Add("@ID", SqlDbType.Int).Value = Convert.ToInt32(hfBusID.Value);

                    con.Open();
                    cmd.ExecuteNonQuery();
                }

                AuditLog.Write((isNew ? "Added" : "Updated") + " bus " + busNumber);
                ClearForm();
                LoadBuses();
                ShowMessage(isNew ? "Bus added successfully." : "Bus updated successfully.", true);
            }
            catch (SqlException ex)
            {
                // 2601 / 2627 = UNIQUE index or constraint violation. BusNumber and
                // RegistrationNumber are both UNIQUE, so tell the user which one clashed.
                if (ex.Number == 2601 || ex.Number == 2627)
                {
                    string clash = ex.Message.IndexOf("RegistrationNumber", StringComparison.OrdinalIgnoreCase) >= 0
                        ? "registration number"
                        : "bus number";
                    ShowMessage("That " + clash + " is already on another bus. Enter a different one.", false);
                }
                else
                {
                    ShowMessage("The bus could not be saved. Please try again.", false);
                }
            }
            catch (Exception)
            {
                ShowMessage("Something went wrong while saving the bus.", false);
            }
        }

        // ------------------------------------------------------------------
        //  GRID COMMANDS
        // ------------------------------------------------------------------

        protected void gvBuses_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            int busId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out busId)) return;

            try
            {
                if (e.CommandName == "EditBus") LoadBusForEdit(busId);
                else if (e.CommandName == "DeleteBus") RetireOrDeleteBus(busId);
            }
            catch (SqlException)
            {
                ShowMessage("That action could not be completed. Please try again.", false);
            }
        }

        private void LoadBusForEdit(int id)
        {
            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand("SELECT * FROM Buses WHERE BusID = @ID", con))
            {
                cmd.Parameters.Add("@ID", SqlDbType.Int).Value = id;
                con.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read()) { ShowMessage("That bus no longer exists.", false); return; }

                    hfBusID.Value           = reader["BusID"].ToString();
                    txtBusNumber.Text       = reader["BusNumber"].ToString();
                    txtRegNumber.Text       = reader["RegistrationNumber"].ToString();
                    txtCapacity.Text        = reader["Capacity"].ToString();
                    txtModel.Text           = reader["Model"].ToString();
                    txtYear.Text            = reader["YearManufactured"].ToString();
                    SelectIfPresent(ddlFuel, reader["FuelType"].ToString());
                    SelectIfPresent(ddlStatus, reader["Status"].ToString());
                }
            }
        }

        /// <summary>Selecting a value the list does not contain throws; this guards against that.</summary>
        private static void SelectIfPresent(DropDownList list, string value)
        {
            ListItem item = list.Items.FindByValue(value);
            list.SelectedIndex = item == null ? 0 : list.Items.IndexOf(item);
        }

        /// <summary>
        /// SPEC 1.7 - SAFE DELETE.
        /// Counts dependants first. If the bus is referenced anywhere it is retired rather
        /// than deleted, and the user is told exactly what is holding it. Only a completely
        /// unreferenced bus is physically removed, which keeps the demo database tidy
        /// without ever orphaning a schedule or a fuel log.
        /// </summary>
        private void RetireOrDeleteBus(int id)
        {
            const string countQuery = @"
                SELECT (SELECT COUNT(*) FROM Schedules   WHERE BusID = @ID) AS ScheduleCount,
                       (SELECT COUNT(*) FROM FuelLogs    WHERE BusID = @ID) AS FuelCount,
                       (SELECT COUNT(*) FROM Maintenance WHERE BusID = @ID) AS MaintenanceCount,
                       (SELECT BusNumber FROM Buses      WHERE BusID = @ID) AS BusNumber";

            int schedules, fuelLogs, maintenance;
            string busNumber;

            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(countQuery, con))
            {
                cmd.Parameters.Add("@ID", SqlDbType.Int).Value = id;
                con.Open();

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read()) { ShowMessage("That bus no longer exists.", false); return; }

                    schedules   = Convert.ToInt32(reader["ScheduleCount"]);
                    fuelLogs    = Convert.ToInt32(reader["FuelCount"]);
                    maintenance = Convert.ToInt32(reader["MaintenanceCount"]);
                    busNumber   = reader["BusNumber"] == DBNull.Value ? "?" : reader["BusNumber"].ToString();
                }
            }

            int dependants = schedules + fuelLogs + maintenance;

            if (dependants == 0)
            {
                using (var con = new SqlConnection(ConnectionString))
                using (var cmd = new SqlCommand("DELETE FROM Buses WHERE BusID = @ID", con))
                {
                    cmd.Parameters.Add("@ID", SqlDbType.Int).Value = id;
                    con.Open();
                    cmd.ExecuteNonQuery();
                }

                AuditLog.Write("Deleted bus " + busNumber + " (no dependent records)");
                LoadBuses();
                ShowMessage("Bus " + busNumber + " was deleted. It had no history attached.", true);
                return;
            }

            // Soft delete - UC2 alternate flow A2.
            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand("UPDATE Buses SET Status = 'Retired' WHERE BusID = @ID", con))
            {
                cmd.Parameters.Add("@ID", SqlDbType.Int).Value = id;
                con.Open();
                cmd.ExecuteNonQuery();
            }

            AuditLog.Write("Retired bus " + busNumber);
            LoadBuses();

            ShowMessage(string.Format(CultureInfo.CurrentCulture,
                "Bus {0} was retired rather than deleted - it has {1} schedule(s), {2} fuel log(s) " +
                "and {3} maintenance record(s) attached. It no longer appears when assigning " +
                "schedules, but its history is preserved.",
                busNumber, schedules, fuelLogs, maintenance), true);
        }

        // ------------------------------------------------------------------
        //  FORM HELPERS
        // ------------------------------------------------------------------

        protected void btnClear_Click(object sender, EventArgs e) { ClearForm(); }

        protected void btnShowAdd_Click(object sender, EventArgs e)
        {
            ClearForm();
            lblMsg.Visible = false;
        }

        private void ClearForm()
        {
            hfBusID.Value = string.Empty;
            txtBusNumber.Text = string.Empty;
            txtRegNumber.Text = string.Empty;
            txtCapacity.Text = string.Empty;
            txtModel.Text = string.Empty;
            txtYear.Text = string.Empty;
            ddlFuel.SelectedIndex = 0;
            ddlStatus.SelectedIndex = 0;
        }

        private void ShowMessage(string message, bool success)
        {
            lblMsg.Text = message;
            lblMsg.CssClass = success ? "msg-success" : "msg-error";
            lblMsg.Visible = !string.IsNullOrEmpty(message);
        }
    }
}
