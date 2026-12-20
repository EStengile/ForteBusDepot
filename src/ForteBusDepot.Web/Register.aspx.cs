using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Text.RegularExpressions;
using ForteBusDepot.Core.Security;

namespace ForteBusDepot.Web
{
    /// <summary>
    /// Public self-service registration.
    ///
    /// CHANGE SPECIFICATION v1.0, item 1.3 - REGISTRATION RESTRICTED TO PASSENGER
    /// -------------------------------------------------------------------------
    /// Self-service registration creates PASSENGER accounts only. The role radio
    /// buttons are removed from the markup and the role is looked up by constant here,
    /// so the page cannot mint a privileged account even if someone posts a forged
    /// form. Privileged accounts are provisioned by the System Administrator:
    ///
    ///     staff accounts  -> Manage Users   (UC1)
    ///     driver accounts -> Manage Drivers (UC3)
    ///
    /// Demo line: "self-service registration is passenger-only; privileged roles are
    /// provisioned by the System Administrator."
    ///
    /// NOTE ON Users.Username (spec Part 2.1)
    /// --------------------------------------
    /// Username currently duplicates Email and is NOT NULL UNIQUE, so this page still
    /// writes Email into it. When the Part 2 migration drops the column, delete the two
    /// lines marked [PART-2] below in the SAME commit as ManageUsers, ManageDrivers,
    /// Login and AppAuth - not before, or the insert fails.
    ///
    /// SPRINT 3 - FORT HARE STUDENTS ONLY (05_Sprint3_StudentVerification.sql)
    /// ----------------------------------------------------------------------
    /// The service is for University of Fort Hare students. The email entered must be
    /// an active student email in dbo.StudentRegistry (the stand-in for the student
    /// database); otherwise the page answers "You are not a Fort Hare student." and
    /// nothing is written. The student email is the only identity field on the form:
    /// the name, surname and student number come from the registry ("never type what
    /// the system knows"). The check runs again on submit, because a posted form can
    /// be forged. One account per student (UX_Users_StudentNumber).
    ///
    /// Known limitation: there is no email confirmation step, so the page trusts that
    /// the person typing a student email owns it. A production system would email a
    /// one-time link before activating the account.
    /// </summary>
    public partial class Register : System.Web.UI.Page
    {
        /// <summary>
        /// The only role this page may ever create. Spec 1.3.
        /// Matches the RoleName seeded by BusDepo.sql.
        /// </summary>
        private const string PassengerRoleName = "Passenger";

        /// <summary>Pragmatic server-side email shape check (spec 1.5 pattern).</summary>
        private const string EmailPattern = @"^[^@\s]+@[^@\s]+\.[A-Za-z]{2,}$";

        /// <summary>Domain of every Fort Hare student email.</summary>
        private const string StudentEmailDomain = "@ufh.ac.za";

        private const string NotAStudentMessage = "You are not a Fort Hare student.";

        /// <summary>A verified row from dbo.StudentRegistry.</summary>
        private sealed class StudentRecord
        {
            public string StudentNumber;
            public string FirstName;
            public string LastName;
            public string FullName { get { return (FirstName + " " + LastName).Trim(); } }
        }

        private string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                lblError.Visible = false;

                // Settings > System Status: registration is open only while Active.
                if (!SystemSettingsService.RegistrationOpen())
                {
                    ShowError(SystemSettingsService.ClosedMessage());
                    btnRegister.Enabled = false;
                }
            }
        }

        /// <summary>
        /// Runs when the student email loses focus (AutoPostBack). Looks the email up in
        /// the student database and tells the student who the system has identified.
        /// This is a convenience only; btnRegister_Click checks again.
        /// </summary>
        protected void txtEmail_TextChanged(object sender, EventArgs e)
        {
            string email = txtEmail.Text.Trim();
            if (email.Length == 0) { lblError.Visible = false; return; }

            string problem;
            StudentRecord student = VerifyStudent(email, out problem);
            if (student == null)
            {
                ShowError(problem);
                return;
            }

            // Deliberately does not show the student's name or number: anyone can type an
            // email here, so echoing registry details back would leak them.
            ShowSuccess("Fort Hare student email recognised. Choose a password to finish.");
        }

        protected void btnRegister_Click(object sender, EventArgs e)
        {
            // Settings > System Status - checked again on submit, because the status may
            // have changed after the page was opened.
            if (!SystemSettingsService.RegistrationOpen())
            {
                ShowError(SystemSettingsService.ClosedMessage());
                return;
            }

            // Spec 1.5 - code-behind still checks IsValid even where validators exist.
            Page.Validate();
            if (!Page.IsValid) { ShowError("Please correct the highlighted fields."); return; }

            string email    = txtEmail.Text.Trim();
            string phone    = txtPhone.Text.Trim();
            string password = txtPassword.Text;

            // ---------- Server-side validation ----------
            if (!chkTerms.Checked)
            {
                ShowError("You must accept the terms before creating an account.");
                return;
            }

            if (string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password))
            {
                ShowError("Complete all required fields.");
                return;
            }

            if (!Regex.IsMatch(email, EmailPattern))
            {
                ShowError("Enter a valid email address, for example 202300001@ufh.ac.za.");
                return;
            }

            if (password.Length < PasswordHasher.MinimumLength)
            {
                ShowError("Your password must be at least " + PasswordHasher.MinimumLength + " characters long.");
                return;
            }

            // ---------- Sprint 3: Fort Hare students only ----------
            // Checked again here, whatever the email lookup showed earlier.
            string problem;
            StudentRecord student = VerifyStudent(email, out problem);
            if (student == null)
            {
                ShowError(problem);
                return;
            }

            // The registry supplies the stored name; the form never asks for it.
            string fullName = student.FullName;

            const string roleQuery      = "SELECT RoleID FROM dbo.Roles WHERE RoleName = @RoleName";
            const string duplicateQuery = "SELECT COUNT(1) FROM dbo.Users WHERE Email = @Email OR StudentNumber = @StudentNumber";
            const string insertQuery    = @"
                INSERT INTO dbo.Users
                    (FullName, Email, PhoneNumber, Username, PasswordHash, RoleID, IsActive, DateCreated, StudentNumber)
                VALUES
                    (@FullName, @Email, @PhoneNumber, @Username, @PasswordHash, @RoleID, 1, GETDATE(), @StudentNumber)";

            try
            {
                using (var connection = new SqlConnection(ConnectionString))
                {
                    connection.Open();

                    // ---------- Role is fixed, never taken from the form ----------
                    int roleId;
                    using (var roleCommand = new SqlCommand(roleQuery, connection))
                    {
                        roleCommand.Parameters.AddWithValue("@RoleName", PassengerRoleName);
                        object result = roleCommand.ExecuteScalar();

                        if (result == null || result == DBNull.Value)
                        {
                            // The Roles table has not been seeded - see BusDepo.sql, spec 1.8.
                            ShowError("Registration is temporarily unavailable. Please contact the depot.");
                            return;
                        }
                        roleId = Convert.ToInt32(result);
                    }

                    // ---------- Friendly duplicate handling ----------
                    using (var duplicateCommand = new SqlCommand(duplicateQuery, connection))
                    {
                        duplicateCommand.Parameters.AddWithValue("@Email", email);
                        duplicateCommand.Parameters.AddWithValue("@StudentNumber", student.StudentNumber);
                        if (Convert.ToInt32(duplicateCommand.ExecuteScalar()) > 0)
                        {
                            ShowError("An account already exists for this student. Try signing in instead.");
                            return;
                        }
                    }

                    // ---------- Create the passenger account ----------
                    using (var command = new SqlCommand(insertQuery, connection))
                    {
                        command.Parameters.AddWithValue("@FullName", fullName);
                        command.Parameters.AddWithValue("@Email", email);
                        command.Parameters.AddWithValue("@PhoneNumber",
                            string.IsNullOrWhiteSpace(phone) ? (object)DBNull.Value : phone);
                        command.Parameters.AddWithValue("@Username", email);            // [PART-2] delete with the column
                        command.Parameters.AddWithValue("@PasswordHash", PasswordHasher.Hash(password));
                        command.Parameters.AddWithValue("@RoleID", roleId);
                        command.Parameters.AddWithValue("@StudentNumber", student.StudentNumber);
                        command.ExecuteNonQuery();
                    }
                }

                ShowSuccess("Account created successfully. You can now sign in.");
                ClearForm();
                AuditLog.Write("Passenger self-registration: " + email + " (student " + student.StudentNumber + ")");
            }
            catch (SqlException ex)
            {
                // 2601/2627 = UNIQUE constraint violation. Anything else is a real fault.
                if (ex.Number == 2601 || ex.Number == 2627)
                {
                    ShowError("An account already exists for this student.");
                }
                else
                {
                    ShowError("Your account could not be created. Please try again.");
                }
            }
            catch (Exception)
            {
                // Spec 1.5 - never show the marker a yellow screen.
                ShowError("Something went wrong while creating your account. Please try again.");
            }
        }

        /// <summary>
        /// Cross-references the email with dbo.StudentRegistry. Returns the student, or
        /// null with the reason in <paramref name="problem"/>. The reason begins with
        /// "You are not a Fort Hare student." whenever the email is not a current
        /// student's email.
        /// </summary>
        private StudentRecord VerifyStudent(string email, out string problem)
        {
            problem = null;
            email = (email ?? string.Empty).Trim().ToLowerInvariant();

            if (!Regex.IsMatch(email, EmailPattern))
            {
                problem = "Enter a valid email address, for example 202300001@ufh.ac.za.";
                return null;
            }

            if (!email.EndsWith(StudentEmailDomain, StringComparison.Ordinal))
            {
                problem = NotAStudentMessage + " Register with your Fort Hare student email (ending in "
                          + StudentEmailDomain + ").";
                return null;
            }

            const string lookupQuery = @"
                SELECT StudentNumber, FirstName, LastName, IsActive
                FROM   dbo.StudentRegistry
                WHERE  StudentEmail = @Email";

            try
            {
                using (var connection = new SqlConnection(ConnectionString))
                using (var command = new SqlCommand(lookupQuery, connection))
                {
                    command.Parameters.AddWithValue("@Email", email);
                    connection.Open();
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        if (!reader.Read())
                        {
                            problem = NotAStudentMessage;
                            return null;
                        }

                        if (!Convert.ToBoolean(reader["IsActive"]))
                        {
                            problem = NotAStudentMessage + " This student record is no longer active.";
                            return null;
                        }

                        return new StudentRecord
                        {
                            StudentNumber = Convert.ToString(reader["StudentNumber"]),
                            FirstName     = Convert.ToString(reader["FirstName"]),
                            LastName      = Convert.ToString(reader["LastName"])
                        };
                    }
                }
            }
            catch (Exception)
            {
                // Missing table (05 script not run) or database unavailable.
                problem = "Student verification is temporarily unavailable. Please try again later.";
                return null;
            }
        }

        private void ClearForm()
        {
            txtEmail.Text     = string.Empty;
            txtPhone.Text     = string.Empty;
            txtPassword.Text  = string.Empty;
            chkTerms.Checked  = false;
        }

        private void ShowError(string message)
        {
            lblError.Visible  = true;
            lblError.CssClass = "error-banner";
            lblError.Text     = message;
        }

        private void ShowSuccess(string message)
        {
            lblError.Visible  = true;
            lblError.CssClass = "success-banner";
            lblError.Text     = message;
        }
    }
}
