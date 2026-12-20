using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace ForteBusDepot.Web.AdminPages
{
    /// <summary>
    /// Sprint 3 - Manage Students.
    ///
    /// The System Administrator maintains dbo.StudentRegistry, the stand-in for the
    /// University of Fort Hare student database (05_Sprint3_StudentVerification.sql).
    /// Passenger registration accepts only an active student email listed here, so a
    /// student is added on this page before they create an account. This replaces
    /// adding students by running SQL scripts.
    ///
    ///   Add        student number, names and email. A blank email defaults to
    ///              studentnumber@ufh.ac.za ("never type what the system knows").
    ///   Edit       names and email. The student number is the key and is fixed.
    ///              A registered student's email is also their sign-in, so it is
    ///              not changed here; their name is kept in step on dbo.Users.
    ///   Deactivate the student can no longer register, and a linked passenger
    ///              account is deactivated with it. Reactivate reverses both.
    ///   Remove     only for a student with no account (for example, a typing
    ///              mistake). A registered student is deactivated instead, so the
    ///              account and its tickets keep their history (spec 1.7).
    /// </summary>
    public partial class ManageStudents : Page
    {
        private const string EmailPattern = @"^[^@\s]+@[^@\s]+\.[A-Za-z]{2,}$";
        private const string StudentNumberPattern = @"^[A-Za-z0-9]{4,20}$";
        private const string StudentEmailDomain = "@ufh.ac.za";

        private string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack) return;

            try { LoadStudents(); }
            catch (SqlException) { ShowMessage("Student data could not be loaded.", false); }
        }

        // ------------------------------------------------------------------
        //  LIST
        // ------------------------------------------------------------------

        private void LoadStudents()
        {
            const string query = @"
                SELECT s.StudentNumber,
                       s.FirstName + ' ' + s.LastName AS FullName,
                       s.StudentEmail,
                       CAST(s.IsActive AS bit) AS IsActive,
                       CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.Users u
                                              WHERE u.StudentNumber = s.StudentNumber)
                                 THEN 1 ELSE 0 END AS bit) AS HasAccount
                FROM   dbo.StudentRegistry s
                WHERE  @Search = ''
                   OR  s.StudentNumber LIKE '%' + @Search + '%'
                   OR  s.FirstName + ' ' + s.LastName LIKE '%' + @Search + '%'
                   OR  s.StudentEmail LIKE '%' + @Search + '%'
                ORDER BY s.LastName, s.FirstName";

            using (var connection = new SqlConnection(ConnectionString))
            using (var command = new SqlCommand(query, connection))
            using (var adapter = new SqlDataAdapter(command))
            {
                command.Parameters.Add("@Search", SqlDbType.VarChar, 100).Value = txtSearch.Text.Trim();

                var students = new DataTable();
                adapter.Fill(students);
                gvStudents.DataSource = students;
                gvStudents.DataBind();
            }

            LoadCounts();
        }

        /// <summary>
        /// Tiles count the whole registry, not the filtered list. SQL Server does not
        /// allow a subquery inside SUM, so registered students are found with a join.
        /// </summary>
        private void LoadCounts()
        {
            const string query = @"
                SELECT COUNT(*),
                       SUM(CASE WHEN s.IsActive = 0 THEN 1 ELSE 0 END),
                       SUM(CASE WHEN a.StudentNumber IS NOT NULL THEN 1 ELSE 0 END)
                FROM   dbo.StudentRegistry s
                       LEFT JOIN (SELECT DISTINCT StudentNumber
                                  FROM   dbo.Users
                                  WHERE  StudentNumber IS NOT NULL) a
                              ON a.StudentNumber = s.StudentNumber";

            using (var connection = new SqlConnection(ConnectionString))
            using (var command = new SqlCommand(query, connection))
            {
                connection.Open();
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    int total = 0, inactive = 0, registered = 0;
                    if (reader.Read())
                    {
                        total      = reader.IsDBNull(0) ? 0 : reader.GetInt32(0);
                        inactive   = reader.IsDBNull(1) ? 0 : reader.GetInt32(1);
                        registered = reader.IsDBNull(2) ? 0 : reader.GetInt32(2);
                    }

                    lblTotalStudents.Text = total.ToString("N0", CultureInfo.CurrentCulture);
                    lblRegistered.Text    = registered.ToString("N0", CultureInfo.CurrentCulture);
                    lblInactive.Text      = inactive.ToString("N0", CultureInfo.CurrentCulture);
                    litCountTag.Text = string.Format(CultureInfo.CurrentCulture,
                        "{0:N0} student{1}", total, total == 1 ? string.Empty : "s");
                }
            }
        }

        protected void btnSearch_Click(object sender, EventArgs e)
        {
            try { LoadStudents(); }
            catch (SqlException) { ShowMessage("The search could not be completed.", false); }
        }

        // ------------------------------------------------------------------
        //  ADD / EDIT
        // ------------------------------------------------------------------

        private bool IsEditing
        {
            get { return !string.IsNullOrEmpty(hfEditStudentNumber.Value); }
        }

        protected void btnSave_Click(object sender, EventArgs e)
        {
            string studentNumber = IsEditing ? hfEditStudentNumber.Value : txtStudentNumber.Text.Trim();
            string firstName = txtFirstName.Text.Trim();
            string lastName  = txtLastName.Text.Trim();
            string email     = txtStudentEmail.Text.Trim().ToLowerInvariant();

            // ---------- Validation ----------
            if (!Regex.IsMatch(studentNumber, StudentNumberPattern))
            { ShowMessage("Enter a student number of 4 to 20 letters or digits.", false); return; }

            if (firstName.Length == 0 || lastName.Length == 0)
            { ShowMessage("Enter the student's first name and surname.", false); return; }

            if (email.Length == 0)
                email = studentNumber.ToLowerInvariant() + StudentEmailDomain;

            if (!Regex.IsMatch(email, EmailPattern))
            { ShowMessage("Enter a valid student email address.", false); return; }

            if (!email.EndsWith(StudentEmailDomain, StringComparison.Ordinal))
            { ShowMessage("The student email must end in " + StudentEmailDomain + ".", false); return; }

            try
            {
                if (IsEditing) UpdateStudent(studentNumber, firstName, lastName, email);
                else           InsertStudent(studentNumber, firstName, lastName, email);
            }
            catch (SqlException ex)
            {
                if (ex.Number == 2601 || ex.Number == 2627)
                    ShowMessage("That student number or email is already in the student database.", false);
                else
                    ShowMessage("The student could not be saved. Please try again.", false);
            }
            catch (Exception)
            {
                ShowMessage("Something went wrong while saving the student.", false);
            }
        }

        private void InsertStudent(string studentNumber, string firstName, string lastName, string email)
        {
            const string query = @"
                INSERT INTO dbo.StudentRegistry (StudentNumber, FirstName, LastName, StudentEmail, IsActive)
                SELECT @StudentNumber, @FirstName, @LastName, @Email, 1
                WHERE NOT EXISTS (SELECT 1 FROM dbo.StudentRegistry
                                  WHERE StudentNumber = @StudentNumber OR StudentEmail = @Email);";

            using (var connection = new SqlConnection(ConnectionString))
            using (var command = new SqlCommand(query, connection))
            {
                AddStudentParameters(command, studentNumber, firstName, lastName, email);
                connection.Open();
                if (command.ExecuteNonQuery() == 0)
                {
                    ShowMessage("That student number or email is already in the student database.", false);
                    return;
                }
            }

            ResetForm();
            LoadStudents();
            AuditLog.Write("Added student: " + studentNumber);
            ShowMessage("Student added. They can now register with " + email + ".", true);
        }

        /// <summary>
        /// Names and email change together; a registered student's email is their
        /// sign-in, so it may not change, and their account name is kept in step.
        /// </summary>
        private void UpdateStudent(string studentNumber, string firstName, string lastName, string email)
        {
            const string query = @"
                DECLARE @HasAccount bit =
                    CASE WHEN EXISTS (SELECT 1 FROM dbo.Users WHERE StudentNumber = @StudentNumber)
                         THEN 1 ELSE 0 END;

                IF @HasAccount = 1 AND NOT EXISTS (SELECT 1 FROM dbo.StudentRegistry
                                                   WHERE StudentNumber = @StudentNumber
                                                     AND StudentEmail = @Email)
                BEGIN
                    SELECT -1;   -- email change refused
                    RETURN;
                END

                BEGIN TRANSACTION;
                    UPDATE dbo.StudentRegistry
                       SET FirstName = @FirstName, LastName = @LastName, StudentEmail = @Email
                     WHERE StudentNumber = @StudentNumber;

                    UPDATE dbo.Users
                       SET FullName = @FirstName + ' ' + @LastName
                     WHERE StudentNumber = @StudentNumber;
                COMMIT TRANSACTION;

                SELECT 1;";

            int result;
            using (var connection = new SqlConnection(ConnectionString))
            using (var command = new SqlCommand(query, connection))
            {
                AddStudentParameters(command, studentNumber, firstName, lastName, email);
                connection.Open();
                result = Convert.ToInt32(command.ExecuteScalar());
            }

            if (result == -1)
            {
                ShowMessage("This student already has an account, and the email is their sign-in, " +
                            "so it cannot be changed here.", false);
                return;
            }

            ResetForm();
            LoadStudents();
            AuditLog.Write("Updated student: " + studentNumber);
            ShowMessage("Student updated.", true);
        }

        private static void AddStudentParameters(SqlCommand command, string studentNumber,
                                                 string firstName, string lastName, string email)
        {
            command.Parameters.Add("@StudentNumber", SqlDbType.VarChar, 20).Value = studentNumber;
            command.Parameters.Add("@FirstName", SqlDbType.VarChar, 50).Value = firstName;
            command.Parameters.Add("@LastName", SqlDbType.VarChar, 50).Value = lastName;
            command.Parameters.Add("@Email", SqlDbType.VarChar, 100).Value = email;
        }

        protected void btnCancelEdit_Click(object sender, EventArgs e)
        {
            ResetForm();
            lblMsg.Visible = false;
        }

        // ------------------------------------------------------------------
        //  ROW COMMANDS
        // ------------------------------------------------------------------

        protected void gvStudents_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            string studentNumber = Convert.ToString(e.CommandArgument);
            if (string.IsNullOrEmpty(studentNumber)) return;

            try
            {
                switch (e.CommandName)
                {
                    case "EditStudent":   BeginEdit(studentNumber);     break;
                    case "ToggleStatus":  ToggleStatus(studentNumber);  break;
                    case "RemoveStudent": RemoveStudent(studentNumber); break;
                }
            }
            catch (SqlException)
            {
                ShowMessage("That student could not be updated. Please try again.", false);
            }
        }

        private void BeginEdit(string studentNumber)
        {
            const string query = @"
                SELECT FirstName, LastName, StudentEmail
                FROM   dbo.StudentRegistry
                WHERE  StudentNumber = @StudentNumber";

            using (var connection = new SqlConnection(ConnectionString))
            using (var command = new SqlCommand(query, connection))
            {
                command.Parameters.Add("@StudentNumber", SqlDbType.VarChar, 20).Value = studentNumber;
                connection.Open();
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    if (!reader.Read()) { ShowMessage("That student was not found.", false); return; }

                    hfEditStudentNumber.Value = studentNumber;
                    txtStudentNumber.Text     = studentNumber;
                    txtStudentNumber.ReadOnly = true;
                    txtFirstName.Text         = Convert.ToString(reader["FirstName"]);
                    txtLastName.Text          = Convert.ToString(reader["LastName"]);
                    txtStudentEmail.Text      = Convert.ToString(reader["StudentEmail"]);
                }
            }

            litFormTitle.Text     = "Edit student";
            btnSave.Text          = "Save changes";
            btnCancelEdit.Visible = true;
            lblMsg.Visible        = false;
        }

        /// <summary>
        /// A student who leaves the university loses access: deactivating the student
        /// also deactivates a linked passenger account, and reactivating restores both.
        /// </summary>
        private void ToggleStatus(string studentNumber)
        {
            const string query = @"
                BEGIN TRANSACTION;
                    UPDATE dbo.StudentRegistry
                       SET IsActive = CASE WHEN IsActive = 1 THEN 0 ELSE 1 END
                     WHERE StudentNumber = @StudentNumber;

                    UPDATE u
                       SET u.IsActive = s.IsActive
                      FROM dbo.Users u
                           INNER JOIN dbo.StudentRegistry s ON s.StudentNumber = u.StudentNumber
                     WHERE u.StudentNumber = @StudentNumber;
                COMMIT TRANSACTION;

                SELECT IsActive FROM dbo.StudentRegistry WHERE StudentNumber = @StudentNumber;";

            bool isActive;
            using (var connection = new SqlConnection(ConnectionString))
            using (var command = new SqlCommand(query, connection))
            {
                command.Parameters.Add("@StudentNumber", SqlDbType.VarChar, 20).Value = studentNumber;
                connection.Open();

                object result = command.ExecuteScalar();
                if (result == null || result == DBNull.Value)
                { ShowMessage("That student was not found.", false); return; }

                isActive = Convert.ToBoolean(result);
            }

            LoadStudents();
            AuditLog.Write((isActive ? "Reactivated" : "Deactivated") + " student: " + studentNumber);
            ShowMessage(isActive
                ? "Student reactivated. They can register or sign in again."
                : "Student deactivated. They cannot register, and any passenger account is deactivated.", true);
        }

        /// <summary>Only a student with no account can be removed; see the class note.</summary>
        private void RemoveStudent(string studentNumber)
        {
            const string query = @"
                DELETE FROM dbo.StudentRegistry
                WHERE  StudentNumber = @StudentNumber
                  AND  NOT EXISTS (SELECT 1 FROM dbo.Users WHERE StudentNumber = @StudentNumber);";

            using (var connection = new SqlConnection(ConnectionString))
            using (var command = new SqlCommand(query, connection))
            {
                command.Parameters.Add("@StudentNumber", SqlDbType.VarChar, 20).Value = studentNumber;
                connection.Open();
                if (command.ExecuteNonQuery() == 0)
                {
                    ShowMessage("This student has an account, so they cannot be removed. Deactivate them instead.", false);
                    return;
                }
            }

            if (hfEditStudentNumber.Value == studentNumber) ResetForm();
            LoadStudents();
            AuditLog.Write("Removed student: " + studentNumber);
            ShowMessage("Student removed.", true);
        }

        // ------------------------------------------------------------------
        //  FORM HELPERS
        // ------------------------------------------------------------------

        private void ResetForm()
        {
            hfEditStudentNumber.Value = string.Empty;
            txtStudentNumber.Text     = string.Empty;
            txtStudentNumber.ReadOnly = false;
            txtFirstName.Text         = string.Empty;
            txtLastName.Text          = string.Empty;
            txtStudentEmail.Text      = string.Empty;
            litFormTitle.Text         = "New student";
            btnSave.Text              = "Add student";
            btnCancelEdit.Visible     = false;
        }

        private void ShowMessage(string message, bool success)
        {
            lblMsg.Text     = message;
            lblMsg.CssClass = success ? "admin-msg admin-msg--ok" : "admin-msg admin-msg--warn";
            lblMsg.Visible  = !string.IsNullOrEmpty(message);
        }
    }
}
