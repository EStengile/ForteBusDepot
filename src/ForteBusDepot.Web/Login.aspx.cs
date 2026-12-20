using System;
using System.Configuration;
using System.Data.SqlClient;
using ForteBusDepot.Core.Security;

namespace ForteBusDepot.Web
{
    public partial class Login : System.Web.UI.Page
    {
        /// <summary>A real hash of a random value, checked when the email is unknown.</summary>
        private static readonly string DummyHash = PasswordHasher.Hash(Guid.NewGuid().ToString("N"));

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                lblError.Visible = false;

                // Sent here by Global.asax because Settings > System Status closed the
                // system to this user while they were signed in.
                if (Request.QueryString["closed"] == "1")
                    ShowError(SystemSettingsService.ClosedMessage());
                else if (Request.QueryString["expired"] == "1")
                    ShowError("Your session has ended. Please sign in again.");
            }
        }

        protected void btnLogin_Click(object sender, EventArgs e)
        {
            string email = txtEmail.Text.Trim();
            string password = txtPassword.Text;

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                ShowError("Enter your email and password.");
                return;
            }

            // Too many wrong passwords for this email recently: refuse without checking.
            TimeSpan wait;
            if (Auth.LoginThrottle.IsLockedOut(email, out wait))
            {
                ShowError("Too many failed sign-in attempts. Try again in " + Math.Max(1, (int)Math.Ceiling(wait.TotalMinutes)) + " minutes.");
                return;
            }

            const string query = @"
                SELECT TOP (1) U.UserID, U.FullName, U.Email, U.Username, U.PasswordHash, U.RoleID,
                               R.RoleName, D.DriverID
                FROM dbo.Users AS U
                INNER JOIN dbo.Roles AS R ON R.RoleID = U.RoleID
                LEFT JOIN dbo.Drivers AS D ON D.UserID = U.UserID
                WHERE U.Email = @Email
                  AND U.IsActive = 1;";

            try
            {
                string connectionString = ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString;
                using (var connection = new SqlConnection(connectionString))
                using (var command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@Email", email);
                    connection.Open();

                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        // An unknown email still runs one hash, so the response time does
                        // not reveal which emails have accounts.
                        string storedHash = reader.Read() ? reader["PasswordHash"].ToString() : DummyHash;
                        if (!PasswordHasher.Verify(password, storedHash) || ReferenceEquals(storedHash, DummyHash))
                        {
                            Auth.LoginThrottle.RecordFailure(email);
                            ShowError("Invalid email or password.");
                            return;
                        }

                        Auth.LoginThrottle.RecordSuccess(email);

                        string roleName = reader["RoleName"].ToString();
                        string dashboardUrl = Auth.GetDashboardUrl(roleName);
                        if (dashboardUrl == null)
                        {
                            ShowError("Your account does not have an assigned dashboard. Please contact an administrator.");
                            return;
                        }

                        // Settings > System Status: Maintenance Mode keeps passengers out,
                        // Offline keeps out everyone except the System Administrator.
                        if (!SystemSettingsService.AllowsRole(roleName))
                        {
                            ShowError(SystemSettingsService.ClosedMessage());
                            return;
                        }

                        Session.Clear();
                        Session["UserID"] = reader["UserID"].ToString();
                        Session["FullName"] = reader["FullName"].ToString();
                        Session["UserName"] = reader["FullName"].ToString();
                        Session["Email"] = reader["Email"].ToString();
                        Session["RoleID"] = reader["RoleID"].ToString();
                        Session["RoleName"] = roleName;
                        Session["DriverID"] = reader["DriverID"] == DBNull.Value ? null : reader["DriverID"];
                        Auth.SignIn(Context, reader["Email"].ToString(), roleName);

                        // Spec 1.2 - IsSystemAdministrator() is the canonical check; it
                        // accepts either outcome of the role-string [VOTE].
                        if (Auth.IsSystemAdministrator(roleName))
                        {
                            Session["AdminUser"] = reader["Email"].ToString();
                            Session["AdminName"] = reader["FullName"].ToString();
                        }

                        Response.Redirect("~/" + dashboardUrl, false);
                        Context.ApplicationInstance.CompleteRequest();
                    }
                }
            }
            catch (SqlException)
            {
                ShowError("Unable to sign in right now. Please try again later.");
            }
        }

        private void ShowError(string message)
        {
            lblError.Visible = true;
            lblError.Text = message;
        }
    }
}
