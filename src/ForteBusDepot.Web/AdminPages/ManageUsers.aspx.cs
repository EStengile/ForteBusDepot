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
    /// UC1 - Manage Users.
    ///
    /// CHANGE SPECIFICATION v1.0
    ///   1.2  The role dropdown is bound straight to dbo.Roles, which after
    ///        01_Sprint1_Roles_Patch.sql contains exactly four rows: System Administrator,
    ///        BusDriver, Maintenance and Passenger. The retired DepotManager and
    ///        TicketingStaff rows are gone, so they cannot be selected here.
    ///   1.3  This page (with Manage Drivers) is the ONLY way a privileged account is
    ///        created. Public registration is passenger-only.
    ///   1.5  Server-side email format check, friendly duplicate handling, password
    ///        minimum length, and every handler wrapped in try/catch reporting through
    ///        lblMsg - no yellow screens.
    ///
    /// WHY BusDriver IS NOT IN THE ROLE LIST
    /// ------------------------------------
    /// A driver is two rows, not one: dbo.Users AND dbo.Drivers. This page writes only
    /// the Users row, so creating a BusDriver account here produced an account that did
    /// not appear on Manage Drivers (that grid INNER JOINs Drivers) and could not be
    /// picked in Assign Schedules (same join) - a driver who exists but cannot drive.
    /// Spec 1.3 already says drivers are provisioned via UC3, so BusDriver is filtered
    /// out of the dropdown here and refused server-side. Manage Drivers captures the
    /// licence details and writes both rows in one transaction, and it now also lists
    /// any account already stranded this way so the profile can be completed.
    ///
    /// The three counters at the top of the page were typed into the markup as 7 / 6 / 1
    /// and are now queried, so the page cannot report a total it does not have.
    /// </summary>
    public partial class ManageUsers : Page
    {
        private const string EmailPattern = @"^[^@\s]+@[^@\s]+\.[A-Za-z]{2,}$";

        /// <summary>Provisioned by UC3 (Manage Drivers), never here - see the note above.</summary>
        private const string DriverRoleName = "BusDriver";

        private string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack) return;

            try { LoadRoles(); LoadUsers(); }
            catch (SqlException) { ShowMessage("User data could not be loaded.", false); }
        }

        /// <summary>
        /// Bound to the Roles table rather than a hard-coded list, so the spec 1.2
        /// consolidation is reflected here automatically once the patch script has run.
        /// BusDriver is excluded: that role needs a Drivers row as well, which only
        /// Manage Drivers (UC3) writes.
        /// </summary>
        private void LoadRoles()
        {
            const string query = @"
                SELECT RoleID, RoleName
                FROM   dbo.Roles
                WHERE  RoleName <> @DriverRole
                ORDER BY RoleName";

            using (var connection = new SqlConnection(ConnectionString))
            using (var command = new SqlCommand(query, connection))
            {
                command.Parameters.Add("@DriverRole", SqlDbType.VarChar, 50).Value = DriverRoleName;
                connection.Open();
                ddlRole.DataSource = command.ExecuteReader();
                ddlRole.DataTextField = "RoleName";
                ddlRole.DataValueField = "RoleID";
                ddlRole.DataBind();
                ddlRole.Items.Insert(0, new ListItem("Select role", string.Empty));
            }
        }

        private void LoadUsers()
        {
            const string query = @"
                SELECT u.UserID, u.FullName, u.Email, u.Username, r.RoleName,
                       CAST(ISNULL(u.IsActive, 0) AS bit) AS IsActive
                FROM   dbo.Users u
                       INNER JOIN dbo.Roles r ON r.RoleID = u.RoleID
                ORDER BY u.UserID DESC";

            using (var connection = new SqlConnection(ConnectionString))
            using (var adapter = new SqlDataAdapter(query, connection))
            {
                var users = new DataTable();
                adapter.Fill(users);
                gvUsers.DataSource = users;
                gvUsers.DataBind();

                LoadUserCounts(users);
            }
        }

        /// <summary>
        /// The three tiles at the top of the page. Counted from the rows already bound to
        /// the grid rather than re-queried, so the tiles and the table can never disagree.
        /// </summary>
        private void LoadUserCounts(DataTable users)
        {
            int total = users.Rows.Count;
            int active = 0;

            foreach (DataRow row in users.Rows)
                if (row["IsActive"] != DBNull.Value && Convert.ToBoolean(row["IsActive"]))
                    active++;

            lblTotalUsers.Text = total.ToString("N0", CultureInfo.CurrentCulture);
            lblActiveUsers.Text = active.ToString("N0", CultureInfo.CurrentCulture);
            lblInactiveUsers.Text = (total - active).ToString("N0", CultureInfo.CurrentCulture);

            litUserCountTag.Text = string.Format(CultureInfo.CurrentCulture,
                "{0:N0} account{1}", total, total == 1 ? string.Empty : "s");
        }

        // ------------------------------------------------------------------
        //  CREATE USER
        // ------------------------------------------------------------------

        protected void btnCreate_Click(object sender, EventArgs e)
        {
            Page.Validate();
            if (!Page.IsValid) { ShowMessage("Please correct the highlighted fields.", false); return; }

            string fullName = txtName.Text.Trim();
            string email    = txtEmail.Text.Trim();
            string phone    = txtPhone.Text.Trim();
            string password = txtPassword.Text;

            // ---------- Required fields ----------
            if (string.IsNullOrWhiteSpace(fullName))
            { ShowMessage("Enter the user's full name.", false); return; }

            if (string.IsNullOrWhiteSpace(ddlRole.SelectedValue))
            { ShowMessage("Choose a role for this user.", false); return; }

            // ---------- Email format ----------
            if (!Regex.IsMatch(email, EmailPattern))
            { ShowMessage("Enter a valid email address, for example name@fortedepot.co.za.", false); return; }

            // ---------- Password ----------
            if (string.IsNullOrWhiteSpace(password) || password.Length < PasswordHasher.MinimumLength)
            { ShowMessage("Set a password of at least " + PasswordHasher.MinimumLength + " characters.", false); return; }

            int roleId;
            if (!int.TryParse(ddlRole.SelectedValue, out roleId))
            { ShowMessage("That role is not valid. Reload the page and try again.", false); return; }

            // SPEC 1.3 - server-side, not just a filtered dropdown. A posted RoleID is
            // client input; without this check a tampered post would create the orphaned
            // driver account the dropdown filter exists to prevent.
            if (IsDriverRole(roleId))
            {
                ShowMessage("Driver accounts are created under Manage Drivers, so the licence " +
                            "details are captured with the account. Use that screen instead.", false);
                return;
            }

            // The INSERT ... WHERE NOT EXISTS pattern means a duplicate returns 0 rows
            // affected rather than throwing, which is how the friendly message is produced.
            // [PART-2.1] Username is written from Email and disappears with the column.
            const string query = @"
                INSERT INTO dbo.Users (FullName, Email, PhoneNumber, Username, PasswordHash, RoleID, IsActive, DateCreated)
                SELECT @FullName, @Email, @PhoneNumber, @Username, @PasswordHash, @RoleID, 1, GETDATE()
                WHERE NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Email = @Email);";

            try
            {
                using (var connection = new SqlConnection(ConnectionString))
                using (var command = new SqlCommand(query, connection))
                {
                    command.Parameters.Add("@FullName", SqlDbType.VarChar, 100).Value = fullName;
                    command.Parameters.Add("@Email", SqlDbType.VarChar, 100).Value = email;
                    command.Parameters.Add("@PhoneNumber", SqlDbType.VarChar, 20).Value =
                        string.IsNullOrWhiteSpace(phone) ? (object)DBNull.Value : phone;
                    command.Parameters.Add("@Username", SqlDbType.VarChar, 50).Value = email;
                    command.Parameters.Add("@PasswordHash", SqlDbType.VarChar, 255).Value =
                        PasswordHasher.Hash(password);
                    command.Parameters.Add("@RoleID", SqlDbType.Int).Value = roleId;

                    connection.Open();
                    if (command.ExecuteNonQuery() == 0)
                    {
                        ShowMessage("An account already exists with that email address.", false);
                        return;
                    }
                }

                ClearForm();
                LoadUsers();
                AuditLog.Write("Created user: " + email + " (" + ddlRole.SelectedItem.Text + ")");
                ShowMessage("User created.", true);
            }
            catch (SqlException ex)
            {
                if (ex.Number == 2601 || ex.Number == 2627)
                    ShowMessage("An account already exists with that email address.", false);
                else
                    ShowMessage("The user could not be created. Please try again.", false);
            }
            catch (Exception)
            {
                ShowMessage("Something went wrong while creating the user.", false);
            }
        }

        /// <summary>True when the posted RoleID is the driver role - see the class note.</summary>
        private bool IsDriverRole(int roleId)
        {
            using (var connection = new SqlConnection(ConnectionString))
            using (var command = new SqlCommand(
                "SELECT RoleName FROM dbo.Roles WHERE RoleID = @RoleID", connection))
            {
                command.Parameters.Add("@RoleID", SqlDbType.Int).Value = roleId;
                connection.Open();

                object name = command.ExecuteScalar();
                return name != null && name != DBNull.Value &&
                       string.Equals(Convert.ToString(name), DriverRoleName,
                                     StringComparison.OrdinalIgnoreCase);
            }
        }

        // ------------------------------------------------------------------
        //  ACTIVATE / DEACTIVATE
        // ------------------------------------------------------------------

        /// <summary>
        /// Spec 1.7 in spirit: users are never deleted, only deactivated. AuditLogs.UserID
        /// points at Users, so removing an account would destroy the governance trail that
        /// UC1 exists to produce.
        /// </summary>
        protected void gvUsers_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            int userId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out userId)) return;

            if (e.CommandName == "StartReset") { StartReset(userId); return; }
            if (e.CommandName != "ToggleStatus") return;

            // An administrator deactivating their own account would lock themselves out,
            // and possibly leave the system with no administrator at all.
            if (Convert.ToString(Session["UserID"]) == userId.ToString(System.Globalization.CultureInfo.InvariantCulture))
            {
                ShowMessage("You cannot deactivate your own account.", false);
                return;
            }

            const string query = @"
                UPDATE dbo.Users
                   SET IsActive = CASE WHEN ISNULL(IsActive, 0) = 1 THEN 0 ELSE 1 END
                 WHERE UserID = @UserID;
                SELECT IsActive FROM dbo.Users WHERE UserID = @UserID;";

            try
            {
                bool isActive;
                using (var connection = new SqlConnection(ConnectionString))
                using (var command = new SqlCommand(query, connection))
                {
                    command.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;
                    connection.Open();

                    object result = command.ExecuteScalar();
                    if (result == null || result == DBNull.Value)
                    { ShowMessage("That user was not found.", false); return; }

                    isActive = Convert.ToBoolean(result);
                }

                LoadUsers();
                AuditLog.Write((isActive ? "Reactivated" : "Deactivated") + " user ID: " + userId);
                ShowMessage(isActive ? "User reactivated." : "User deactivated.", true);
            }
            catch (SqlException)
            {
                ShowMessage("That user could not be updated. Please try again.", false);
            }
        }

        // ------------------------------------------------------------------
        //  PASSWORD RESET (November 2026)
        //  There was no way to reset a password, although the help assistant
        //  told users to ask the administrator for one. The administrator now
        //  sets a new password for any account and tells the user what it is.
        //  The password is stored hashed (PasswordHasher), never as text.
        // ------------------------------------------------------------------

        private void StartReset(int userId)
        {
            try
            {
                using (var connection = new SqlConnection(ConnectionString))
                using (var command = new SqlCommand(
                    "SELECT FullName, Email FROM dbo.Users WHERE UserID = @UserID", connection))
                {
                    command.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;
                    connection.Open();
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        if (!reader.Read()) { ShowMessage("That user was not found.", false); return; }

                        litResetWho.Text = Server.HtmlEncode(Convert.ToString(reader["FullName"])
                                           + " (" + Convert.ToString(reader["Email"]) + ")");
                    }
                }

                hfResetUserId.Value = userId.ToString(System.Globalization.CultureInfo.InvariantCulture);
                txtNewPassword.Text = string.Empty;
                txtConfirmNewPassword.Text = string.Empty;
                pnlReset.Visible = true;
                ShowMessage(string.Empty, true);
            }
            catch (SqlException)
            {
                ShowMessage("That user could not be loaded. Please try again.", false);
            }
        }

        protected void btnConfirmReset_Click(object sender, EventArgs e)
        {
            int userId;
            if (!int.TryParse(hfResetUserId.Value, out userId)) { CancelReset(); return; }

            string password = txtNewPassword.Text;
            if (string.IsNullOrEmpty(password) || password.Length < PasswordHasher.MinimumLength)
            { ShowMessage("The new password must be at least " + PasswordHasher.MinimumLength + " characters long.", false); return; }

            if (password != txtConfirmNewPassword.Text)
            { ShowMessage("The two passwords do not match.", false); return; }

            try
            {
                int rows;
                using (var connection = new SqlConnection(ConnectionString))
                using (var command = new SqlCommand(
                    "UPDATE dbo.Users SET PasswordHash = @Hash WHERE UserID = @UserID", connection))
                {
                    command.Parameters.Add("@Hash", SqlDbType.VarChar, 255).Value = PasswordHasher.Hash(password);
                    command.Parameters.Add("@UserID", SqlDbType.Int).Value = userId;
                    connection.Open();
                    rows = command.ExecuteNonQuery();
                }

                if (rows == 0) { ShowMessage("That user was not found.", false); return; }

                AuditLog.Write("Reset password for user ID: " + userId);
                CancelReset();
                ShowMessage("Password reset. Give the new password to the user; they can sign in with it straight away.", true);
            }
            catch (SqlException)
            {
                ShowMessage("The password could not be reset. Please try again.", false);
            }
        }

        protected void btnCancelReset_Click(object sender, EventArgs e)
        {
            CancelReset();
        }

        private void CancelReset()
        {
            pnlReset.Visible = false;
            hfResetUserId.Value = string.Empty;
            txtNewPassword.Text = string.Empty;
            txtConfirmNewPassword.Text = string.Empty;
        }

        // ------------------------------------------------------------------
        //  FORM HELPERS
        // ------------------------------------------------------------------

        private void ClearForm()
        {
            txtName.Text = string.Empty;
            txtEmail.Text = string.Empty;
            txtPhone.Text = string.Empty;
            txtUsername.Text = string.Empty;
            txtPassword.Text = string.Empty;
            ddlRole.SelectedIndex = 0;
        }

        private void ShowMessage(string message, bool success)
        {
            lblMsg.Text = message;
            lblMsg.CssClass = success ? "admin-msg admin-msg--ok" : "admin-msg admin-msg--warn";
            lblMsg.Visible = !string.IsNullOrEmpty(message);
        }
    }
}
