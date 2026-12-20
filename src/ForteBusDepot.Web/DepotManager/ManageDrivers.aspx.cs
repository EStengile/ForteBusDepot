using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Web.UI;
using System.Web.UI.WebControls;
using ForteBusDepot.Web;
using ForteBusDepot.Core.Security;

namespace ForteBusDepot.Web.MasterPages
{
    /// <summary>
    /// UC3 - Manage Drivers.
    ///
    /// CHANGE SPECIFICATION v1.0
    ///   1.5  Server-side email format check; friendly duplicate-email message; licence
    ///        expiry must parse as a date and warns when it is already in the past; and
    ///        crucially the Users insert and the Drivers insert now succeed or fail
    ///        TOGETHER inside a single SQL transaction.
    ///   1.7  Safe delete: a driver with schedules or trip reports is retired rather than
    ///        removed, so historic trips keep resolving to a real person.
    ///   4.3  HireDate defaults to GETDATE() in the schema - no form field asks for it.
    ///
    /// WHY THE TRANSACTION MATTERS
    /// ---------------------------
    /// The previous version ran two separate commands. If the Drivers insert failed - a
    /// bad licence date, say - the Users row had already been committed. The result was
    /// an orphaned user account with the driver RoleID and no Drivers row, which then
    /// broke the Assign Schedules dropdown (it INNER JOINs Drivers to Users). Wrapping
    /// both statements in one transaction makes that impossible.
    ///
    /// ALSO NOTE: the driver RoleID was hard-coded as 3. It is now looked up by name, so
    /// the page keeps working after the spec 1.2 role consolidation renumbers the table.
    ///
    /// ACCOUNTS AWAITING A DRIVER PROFILE
    /// ---------------------------------
    /// The transaction above closes the orphan hole for THIS page, but Manage Users could
    /// still create a BusDriver account on its own - one Users row, no Drivers row. Such a
    /// driver is invisible here (the grid INNER JOINs Drivers) and unusable in Assign
    /// Schedules. Manage Users no longer offers the BusDriver role, and this page now lists
    /// any account already stranded that way so its licence details can be captured and the
    /// missing Drivers row written. Completing a profile inserts ONLY the Drivers row: the
    /// account already exists and is left exactly as Manage Users created it.
    /// </summary>
    public partial class ManageDrivers : System.Web.UI.Page
    {
        private const string DriverRoleName = "BusDriver";
        private const string EmailPattern = @"^[^@\s]+@[^@\s]+\.[A-Za-z]{2,}$";

        private string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack) return;

            try { LoadDrivers(); LoadOrphanAccounts(); }
            catch (SqlException) { ShowError("The driver list could not be loaded."); }
        }

        private void LoadDrivers()
        {
            const string query = @"
                SELECT D.DriverID, U.FullName, U.PhoneNumber, U.Email,
                       D.LicenseNumber, D.Status, D.LicenseExpiryDate
                FROM   Drivers D
                       INNER JOIN Users U ON D.UserID = U.UserID
                ORDER BY D.DriverID DESC";

            using (var con = new SqlConnection(ConnectionString))
            using (var adapter = new SqlDataAdapter(query, con))
            {
                var table = new DataTable();
                adapter.Fill(table);
                gvDrivers.DataSource = table;
                gvDrivers.DataBind();
            }
        }

        // ------------------------------------------------------------------
        //  ACCOUNTS AWAITING A DRIVER PROFILE
        // ------------------------------------------------------------------

        /// <summary>
        /// BusDriver accounts with no Drivers row. The panel hides itself when the list is
        /// empty, so a healthy database shows nothing extra on the screen.
        /// </summary>
        private void LoadOrphanAccounts()
        {
            const string query = @"
                SELECT U.UserID, U.FullName, U.Email, U.PhoneNumber, U.DateCreated
                FROM   dbo.Users U
                       INNER JOIN dbo.Roles   R ON R.RoleID = U.RoleID
                       LEFT  JOIN dbo.Drivers D ON D.UserID = U.UserID
                WHERE  R.RoleName = @RoleName
                  AND  D.DriverID IS NULL
                ORDER BY U.UserID DESC";

            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.Add("@RoleName", SqlDbType.VarChar, 50).Value = DriverRoleName;

                var adapter = new SqlDataAdapter(cmd);
                var table = new DataTable();
                adapter.Fill(table);

                gvOrphans.DataSource = table;
                gvOrphans.DataBind();
                pnlOrphans.Visible = table.Rows.Count > 0;
            }
        }

        /// <summary>
        /// "Complete profile" on the orphan panel. The account fields are filled from the
        /// existing user and locked - this flow captures licence details only, it does not
        /// re-create or edit the account.
        /// </summary>
        protected void gvOrphans_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "CompleteProfile") return;

            int userId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out userId))
            { ShowError("That account could not be identified."); return; }

            const string query = @"
                SELECT U.FullName, U.Email, U.PhoneNumber
                FROM   dbo.Users U
                       INNER JOIN dbo.Roles R ON R.RoleID = U.RoleID
                       LEFT  JOIN dbo.Drivers D ON D.UserID = U.UserID
                WHERE  U.UserID = @UserID AND R.RoleName = @RoleName AND D.DriverID IS NULL";

            try
            {
                using (var con = new SqlConnection(ConnectionString))
                using (var cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;
                    cmd.Parameters.Add("@RoleName", SqlDbType.VarChar, 50).Value = DriverRoleName;
                    con.Open();

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (!reader.Read())
                        {
                            // Someone else completed or removed it between page load and click.
                            ShowError("That account no longer needs a driver profile.");
                            LoadOrphanAccounts();
                            LoadDrivers();
                            return;
                        }

                        txtFullName.Text = Convert.ToString(reader["FullName"]);
                        txtEmail.Text = Convert.ToString(reader["Email"]);
                        txtPhone.Text = reader["PhoneNumber"] == DBNull.Value
                            ? string.Empty : Convert.ToString(reader["PhoneNumber"]);
                        txtUsername.Text = txtEmail.Text;
                    }
                }

                hfCompleteUserId.Value = userId.ToString(CultureInfo.InvariantCulture);
                SetCompletionMode(true, txtFullName.Text);

                txtLicense.Text = string.Empty;
                txtLicenseExpiry.Text = string.Empty;
                txtAddress.Text = string.Empty;
                ddlStatus.SelectedIndex = 0;
            }
            catch (SqlException)
            {
                ShowError("That account could not be loaded. Please try again.");
            }
        }

        protected void btnCancelComplete_Click(object sender, EventArgs e)
        {
            hfCompleteUserId.Value = string.Empty;
            SetCompletionMode(false, null);
            ClearFields();
        }

        /// <summary>
        /// Switches the one form between "register a new driver" and "complete an existing
        /// account". The account fields are disabled rather than hidden so the person
        /// filling the licence in can still see whose profile they are completing.
        /// </summary>
        private void SetCompletionMode(bool completing, string fullName)
        {
            litFormTitle.Text = completing ? "COMPLETE DRIVER PROFILE" : "REGISTER NEW DRIVER";
            btnSaveDriver.Text = completing ? "SAVE DRIVER PROFILE" : "REGISTER DRIVER";

            txtFullName.Enabled = !completing;
            txtEmail.Enabled = !completing;
            txtPhone.Enabled = !completing;
            txtUsername.Enabled = !completing;
            txtPassword.Enabled = !completing;

            pnlCompleting.Visible = completing;
            if (completing)
                lblCompleting.Text = "Completing the driver profile for " + System.Web.HttpUtility.HtmlEncode(fullName) +
                                     ". The account already exists - enter the licence details only.";
        }

        // ------------------------------------------------------------------
        //  CREATE DRIVER  (Users + Drivers, one transaction)
        // ------------------------------------------------------------------

        protected void btnSaveDriver_Click(object sender, EventArgs e)
        {
            Page.Validate();
            if (!Page.IsValid) { ShowError("Please correct the highlighted fields."); return; }

            string fullName = txtFullName.Text.Trim();
            string email    = txtEmail.Text.Trim();
            string phone    = txtPhone.Text.Trim();
            string license  = txtLicense.Text.Trim();
            string address  = txtAddress.Text.Trim();
            string password = txtPassword.Text;

            // Completing an existing account, or registering a brand-new driver?
            int completingUserId;
            bool completing = int.TryParse(hfCompleteUserId.Value, out completingUserId);

            // ---------- Required fields ----------
            if (string.IsNullOrWhiteSpace(license))
            { ShowError("Enter the driver's licence number."); return; }

            // The account fields are only validated when this page is creating the account.
            // In completion mode they are disabled and the account already exists.
            if (!completing)
            {
                if (string.IsNullOrWhiteSpace(fullName))
                { ShowError("Enter the driver's full name."); return; }

                if (string.IsNullOrWhiteSpace(password) || password.Length < PasswordHasher.MinimumLength)
                { ShowError("Set a password of at least " + PasswordHasher.MinimumLength + " characters for the driver's account."); return; }

                if (!Regex.IsMatch(email, EmailPattern))
                { ShowError("Enter a valid email address, for example driver@fortedepot.co.za."); return; }
            }

            // ---------- Licence expiry ----------
            DateTime licenceExpiry;
            if (!DateTime.TryParse(txtLicenseExpiry.Text.Trim(), CultureInfo.CurrentCulture,
                                   DateTimeStyles.None, out licenceExpiry))
            { ShowError("Enter a valid licence expiry date (yyyy-mm-dd)."); return; }

            // Past expiry is a warning, not a block - the depot may still be capturing a
            // driver whose renewal is in progress. The message makes it visible either way.
            bool licenceExpired = licenceExpiry.Date < DateTime.Today;

            if (completing)
            {
                CompleteDriverProfile(completingUserId, license, licenceExpiry, address, licenceExpired);
                return;
            }

            SqlTransaction transaction = null;

            try
            {
                using (var con = new SqlConnection(ConnectionString))
                {
                    con.Open();
                    transaction = con.BeginTransaction();

                    // ---------- Duplicate email check inside the transaction ----------
                    using (var check = new SqlCommand(
                        "SELECT COUNT(1) FROM dbo.Users WHERE Email = @Email", con, transaction))
                    {
                        check.Parameters.Add("@Email", SqlDbType.VarChar, 100).Value = email;
                        if (Convert.ToInt32(check.ExecuteScalar()) > 0)
                        {
                            transaction.Rollback();
                            ShowError("A user account already exists with that email address.");
                            return;
                        }
                    }

                    // ---------- Role lookup (no more hard-coded 3) ----------
                    int roleId;
                    using (var roleCmd = new SqlCommand(
                        "SELECT RoleID FROM dbo.Roles WHERE RoleName = @RoleName", con, transaction))
                    {
                        roleCmd.Parameters.Add("@RoleName", SqlDbType.VarChar, 50).Value = DriverRoleName;
                        object result = roleCmd.ExecuteScalar();

                        if (result == null || result == DBNull.Value)
                        {
                            transaction.Rollback();
                            ShowError("The BusDriver role is missing. Run 01_Sprint1_Roles_Patch.sql first.");
                            return;
                        }
                        roleId = Convert.ToInt32(result);
                    }

                    // ---------- 1 of 2: the user account ----------
                    int userId;
                    const string userQuery = @"
                        INSERT INTO Users (FullName, Email, PhoneNumber, Username, PasswordHash, RoleID, IsActive, DateCreated)
                        VALUES (@FullName, @Email, @Phone, @Username, @Password, @RoleID, 1, GETDATE());
                        SELECT CAST(SCOPE_IDENTITY() AS int);";

                    using (var cmdUser = new SqlCommand(userQuery, con, transaction))
                    {
                        cmdUser.Parameters.Add("@FullName", SqlDbType.VarChar, 100).Value = fullName;
                        cmdUser.Parameters.Add("@Email", SqlDbType.VarChar, 100).Value = email;
                        cmdUser.Parameters.Add("@Phone", SqlDbType.VarChar, 20).Value =
                            string.IsNullOrWhiteSpace(phone) ? (object)DBNull.Value : phone;
                        // [PART-2.1] Username duplicates Email and is due to be dropped.
                        cmdUser.Parameters.Add("@Username", SqlDbType.VarChar, 50).Value = email;
                        cmdUser.Parameters.Add("@Password", SqlDbType.VarChar, 255).Value =
                            PasswordHasher.Hash(password);
                        cmdUser.Parameters.Add("@RoleID", SqlDbType.Int).Value = roleId;

                        userId = Convert.ToInt32(cmdUser.ExecuteScalar());
                    }

                    // ---------- 2 of 2: the driver record ----------
                    const string driverQuery = @"
                        INSERT INTO Drivers (UserID, LicenseNumber, LicenseExpiryDate, Address, HireDate, Status)
                        VALUES (@UserID, @LicenseNumber, @LicenseExpiryDate, @Address, GETDATE(), @Status)";

                    using (var cmdDriver = new SqlCommand(driverQuery, con, transaction))
                    {
                        cmdDriver.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;
                        cmdDriver.Parameters.Add("@LicenseNumber", SqlDbType.VarChar, 50).Value = license;
                        cmdDriver.Parameters.Add("@LicenseExpiryDate", SqlDbType.Date).Value = licenceExpiry.Date;
                        cmdDriver.Parameters.Add("@Address", SqlDbType.VarChar, 255).Value =
                            string.IsNullOrWhiteSpace(address) ? (object)DBNull.Value : address;
                        cmdDriver.Parameters.Add("@Status", SqlDbType.VarChar, 50).Value = ddlStatus.SelectedValue;

                        cmdDriver.ExecuteNonQuery();
                    }

                    // Both rows or neither.
                    transaction.Commit();
                }

                AuditLog.Write("Registered driver: " + fullName + " (" + email + ")");
                ClearFields();
                LoadDrivers();
                LoadOrphanAccounts();

                ShowSuccess(licenceExpired
                    ? "Driver registered. WARNING: the licence expiry date is in the past - " +
                      "confirm the renewal before assigning this driver to a trip."
                    : "Driver registered successfully.");
            }
            catch (SqlException ex)
            {
                RollbackQuietly(transaction);

                if (ex.Number == 2601 || ex.Number == 2627)
                    ShowError("A user account already exists with that email address.");
                else
                    ShowError("The driver could not be registered. No changes were saved.");
            }
            catch (Exception)
            {
                RollbackQuietly(transaction);
                ShowError("Something went wrong while registering the driver. No changes were saved.");
            }
        }

        /// <summary>
        /// Writes the missing Drivers row for an account that already exists. No Users row is
        /// touched, so this cannot change anyone's credentials or role. The WHERE clause
        /// re-checks the role and the absence of a Drivers row inside the INSERT itself, so a
        /// stale page or a double click cannot produce a second driver record - and
        /// Drivers.UserID is UNIQUE, which catches it at the database as well.
        /// </summary>
        private void CompleteDriverProfile(int userId, string license, DateTime licenceExpiry,
                                           string address, bool licenceExpired)
        {
            const string query = @"
                INSERT INTO dbo.Drivers (UserID, LicenseNumber, LicenseExpiryDate, Address, HireDate, Status)
                SELECT @UserID, @LicenseNumber, @LicenseExpiryDate, @Address, GETDATE(), @Status
                FROM   dbo.Users U
                       INNER JOIN dbo.Roles R ON R.RoleID = U.RoleID
                WHERE  U.UserID = @UserID
                  AND  R.RoleName = @RoleName
                  AND  NOT EXISTS (SELECT 1 FROM dbo.Drivers WHERE UserID = @UserID);";

            try
            {
                using (var con = new SqlConnection(ConnectionString))
                using (var cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;
                    cmd.Parameters.Add("@LicenseNumber", SqlDbType.VarChar, 50).Value = license;
                    cmd.Parameters.Add("@LicenseExpiryDate", SqlDbType.Date).Value = licenceExpiry.Date;
                    cmd.Parameters.Add("@Address", SqlDbType.VarChar, 255).Value =
                        string.IsNullOrWhiteSpace(address) ? (object)DBNull.Value : address;
                    cmd.Parameters.Add("@Status", SqlDbType.VarChar, 50).Value = ddlStatus.SelectedValue;
                    cmd.Parameters.Add("@RoleName", SqlDbType.VarChar, 50).Value = DriverRoleName;

                    con.Open();

                    if (cmd.ExecuteNonQuery() == 0)
                    {
                        ShowError("That account no longer needs a driver profile - it may have been " +
                                  "completed on another screen.");
                        hfCompleteUserId.Value = string.Empty;
                        SetCompletionMode(false, null);
                        ClearFields();
                        LoadDrivers();
                        LoadOrphanAccounts();
                        return;
                    }
                }

                string name = txtFullName.Text;

                AuditLog.Write("Completed driver profile for user ID: " + userId + " (" + name + ")");

                hfCompleteUserId.Value = string.Empty;
                SetCompletionMode(false, null);
                ClearFields();
                LoadDrivers();
                LoadOrphanAccounts();

                ShowSuccess(licenceExpired
                    ? name + " now has a driver profile and can be assigned to trips. WARNING: the " +
                      "licence expiry date is in the past - confirm the renewal first."
                    : name + " now has a driver profile and can be assigned to trips.");
            }
            catch (SqlException ex)
            {
                if (ex.Number == 2601 || ex.Number == 2627)
                    ShowError("That account already has a driver profile.");
                else
                    ShowError("The driver profile could not be saved. No changes were made.");
            }
        }

        /// <summary>Rolling back an already-closed transaction throws; that must not mask the real error.</summary>
        private static void RollbackQuietly(SqlTransaction transaction)
        {
            if (transaction == null) return;
            try { transaction.Rollback(); } catch (InvalidOperationException) { }
        }

        // ------------------------------------------------------------------
        //  SAFE DELETE
        // ------------------------------------------------------------------

        /// <summary>
        /// SPEC 1.7 - a driver referenced by any schedule or trip report is set to
        /// 'Retired' rather than deleted. Schedules.DriverID is NOT NULL, so a hard delete
        /// would either throw a foreign-key error or orphan the trip history that the
        /// driver-performance report depends on.
        /// </summary>
        protected void btnDelete_Click(object sender, EventArgs e)
        {
            var button = sender as LinkButton;
            int driverId;

            if (button == null || !int.TryParse(button.CommandArgument, out driverId))
            { ShowError("That driver could not be identified."); return; }

            const string countQuery = @"
                SELECT (SELECT COUNT(*) FROM Schedules      WHERE DriverID = @ID) AS ScheduleCount,
                       (SELECT COUNT(*) FROM DriverReports  WHERE DriverID = @ID) AS ReportCount,
                       (SELECT U.FullName FROM Drivers D
                          INNER JOIN Users U ON U.UserID = D.UserID
                        WHERE D.DriverID = @ID)                                   AS FullName";

            try
            {
                int schedules, reports;
                string fullName;

                using (var con = new SqlConnection(ConnectionString))
                using (var cmd = new SqlCommand(countQuery, con))
                {
                    cmd.Parameters.Add("@ID", SqlDbType.Int).Value = driverId;
                    con.Open();

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (!reader.Read()) { ShowError("That driver no longer exists."); return; }
                        schedules = Convert.ToInt32(reader["ScheduleCount"]);
                        reports   = Convert.ToInt32(reader["ReportCount"]);
                        fullName  = reader["FullName"] == DBNull.Value ? "?" : reader["FullName"].ToString();
                    }
                }

                if (schedules + reports > 0)
                {
                    using (var con = new SqlConnection(ConnectionString))
                    using (var cmd = new SqlCommand(@"
                        UPDATE Drivers SET Status = 'Retired' WHERE DriverID = @ID;
                        UPDATE Users SET IsActive = 0
                        WHERE UserID = (SELECT UserID FROM Drivers WHERE DriverID = @ID);", con))
                    {
                        cmd.Parameters.Add("@ID", SqlDbType.Int).Value = driverId;
                        con.Open();
                        cmd.ExecuteNonQuery();
                    }

                    AuditLog.Write("Retired driver: " + fullName);
                    LoadDrivers();

                    ShowSuccess(string.Format(CultureInfo.CurrentCulture,
                        "{0} was retired rather than deleted - {1} schedule(s) and {2} trip report(s) " +
                        "reference this driver. The account is deactivated and the driver no longer " +
                        "appears when assigning schedules.", fullName, schedules, reports));
                    return;
                }

                // No history: remove the Drivers row and its Users row together.
                using (var con = new SqlConnection(ConnectionString))
                {
                    con.Open();
                    using (SqlTransaction tx = con.BeginTransaction())
                    using (var cmd = new SqlCommand(@"
                        DECLARE @UserID int = (SELECT UserID FROM Drivers WHERE DriverID = @ID);
                        DELETE FROM Drivers WHERE DriverID = @ID;
                        DELETE FROM Users   WHERE UserID   = @UserID;", con, tx))
                    {
                        cmd.Parameters.Add("@ID", SqlDbType.Int).Value = driverId;
                        cmd.ExecuteNonQuery();
                        tx.Commit();
                    }
                }

                AuditLog.Write("Deleted driver: " + fullName + " (no history)");
                LoadDrivers();
                LoadOrphanAccounts();
                ShowSuccess(fullName + " was deleted. No trips or reports referenced this driver.");
            }
            catch (SqlException)
            {
                ShowError("The driver could not be removed. Please try again.");
            }
        }

        // ------------------------------------------------------------------
        //  EDIT LICENCE DETAILS (November 2026)
        //  Once registered, a driver's licence number, expiry date, status and
        //  address could not be changed by anyone: My Profile only displays
        //  them and this page could only register or delete. EDIT opens a small
        //  form for those four fields; the account itself is not touched.
        // ------------------------------------------------------------------

        private static readonly string[] EditableStatuses = { "Available", "Assigned", "On Leave" };

        protected void btnEditDriver_Click(object sender, EventArgs e)
        {
            var button = sender as LinkButton;
            int driverId;
            if (button == null || !int.TryParse(button.CommandArgument, out driverId))
            { ShowError("That driver could not be identified."); return; }

            try
            {
                using (var con = new SqlConnection(ConnectionString))
                using (var cmd = new SqlCommand(@"
                    SELECT U.FullName, D.LicenseNumber, D.LicenseExpiryDate, D.Status, D.Address
                    FROM   Drivers D INNER JOIN Users U ON U.UserID = D.UserID
                    WHERE  D.DriverID = @ID", con))
                {
                    cmd.Parameters.Add("@ID", SqlDbType.Int).Value = driverId;
                    con.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (!reader.Read()) { ShowError("That driver no longer exists."); return; }

                        litEditDriverName.Text = Server.HtmlEncode(Convert.ToString(reader["FullName"]));
                        txtEditLicense.Text = Convert.ToString(reader["LicenseNumber"]);
                        txtEditExpiry.Text = reader["LicenseExpiryDate"] == DBNull.Value
                            ? string.Empty
                            : Convert.ToDateTime(reader["LicenseExpiryDate"]).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                        txtEditAddress.Text = Convert.ToString(reader["Address"]);

                        // The list always holds the three working statuses; a status
                        // outside them (for example Retired) is added so it is not lost.
                        string status = Convert.ToString(reader["Status"]).Trim();
                        ddlEditStatus.Items.Clear();
                        foreach (string s in EditableStatuses) ddlEditStatus.Items.Add(new ListItem(s, s));
                        if (status.Length > 0 && ddlEditStatus.Items.FindByValue(status) == null)
                            ddlEditStatus.Items.Add(new ListItem(status, status));
                        if (status.Length > 0) ddlEditStatus.SelectedValue = status;
                    }
                }

                hfEditDriverId.Value = driverId.ToString(CultureInfo.InvariantCulture);
                pnlEditDriver.Visible = true;
            }
            catch (SqlException)
            {
                ShowError("That driver could not be loaded. Please try again.");
            }
        }

        protected void btnSaveEdit_Click(object sender, EventArgs e)
        {
            int driverId;
            if (!int.TryParse(hfEditDriverId.Value, out driverId)) { CloseEdit(); return; }

            string license = txtEditLicense.Text.Trim();
            string address = txtEditAddress.Text.Trim();
            string status = ddlEditStatus.SelectedValue;

            if (license.Length == 0) { ShowError("Enter the driver's licence number."); return; }

            DateTime expiry;
            if (!DateTime.TryParse(txtEditExpiry.Text.Trim(), CultureInfo.CurrentCulture,
                                   DateTimeStyles.None, out expiry))
            { ShowError("Enter a valid licence expiry date (yyyy-mm-dd)."); return; }

            try
            {
                string fullName = Server.HtmlDecode(litEditDriverName.Text);
                using (var con = new SqlConnection(ConnectionString))
                using (var cmd = new SqlCommand(@"
                    UPDATE Drivers
                       SET LicenseNumber = @License, LicenseExpiryDate = @Expiry,
                           Status = @Status, Address = @Address
                     WHERE DriverID = @ID", con))
                {
                    cmd.Parameters.Add("@License", SqlDbType.VarChar, 50).Value = license;
                    cmd.Parameters.Add("@Expiry", SqlDbType.Date).Value = expiry.Date;
                    cmd.Parameters.Add("@Status", SqlDbType.VarChar, 50).Value = status;
                    cmd.Parameters.Add("@Address", SqlDbType.VarChar, 255).Value =
                        address.Length == 0 ? (object)DBNull.Value : (address.Length > 255 ? address.Substring(0, 255) : address);
                    cmd.Parameters.Add("@ID", SqlDbType.Int).Value = driverId;
                    con.Open();
                    if (cmd.ExecuteNonQuery() == 0) { ShowError("That driver no longer exists."); return; }
                }

                AuditLog.Write("Updated licence details for driver: " + fullName);
                CloseEdit();
                LoadDrivers();
                ShowSuccess(expiry.Date < DateTime.Today
                    ? fullName + "'s details were saved. Note: the licence expiry date is in the past."
                    : fullName + "'s details were saved.");
            }
            catch (SqlException)
            {
                ShowError("The driver's details could not be saved. Please try again.");
            }
        }

        protected void btnCancelEdit_Click(object sender, EventArgs e)
        {
            CloseEdit();
        }

        private void CloseEdit()
        {
            pnlEditDriver.Visible = false;
            hfEditDriverId.Value = string.Empty;
        }

        // ------------------------------------------------------------------
        //  FORM HELPERS
        // ------------------------------------------------------------------

        private void ClearFields()
        {
            txtFullName.Text = string.Empty;
            txtPhone.Text = string.Empty;
            txtEmail.Text = string.Empty;
            txtUsername.Text = string.Empty;
            txtPassword.Text = string.Empty;
            txtLicense.Text = string.Empty;
            txtLicenseExpiry.Text = string.Empty;
            txtAddress.Text = string.Empty;
            ddlStatus.SelectedIndex = 0;
        }

        private void ShowSuccess(string message)
        {
            pnlSuccess.Visible = true;
            lblSuccess.Text = message;
            pnlError.Visible = false;
        }

        private void ShowError(string message)
        {
            pnlError.Visible = true;
            lblError.Text = message;
            pnlSuccess.Visible = false;
        }
    }
}
