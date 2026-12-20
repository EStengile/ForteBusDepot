using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;


namespace ForteBusDepot.Web.MasterPages
{
    public partial class MyProfile : System.Web.UI.Page
    {
        string connString = ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString;

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                LoadDriverProfile();
            }
        }


        private void LoadDriverProfile()
        {
            if (Session["UserID"] == null)
            {
                Response.Redirect("~/Login.aspx");
                return;
            }

            int userId = Convert.ToInt32(Session["UserID"]);

            using (SqlConnection conn = new SqlConnection(connString))
            {
                string query = @"
                SELECT
                    U.FullName,
                    U.Email,
                    U.PhoneNumber,
                    U.Username,

                    D.DriverID,
                    D.LicenseNumber,
                    D.LicenseExpiryDate,
                    D.Address,
                    D.HireDate,
                    D.Status

                FROM Users U
                LEFT JOIN Drivers D
                    ON U.UserID = D.UserID

                WHERE U.UserID = @UserID";

                SqlCommand cmd = new SqlCommand(query, conn);

                cmd.Parameters.AddWithValue("@UserID", userId);

                conn.Open();

                SqlDataReader reader = cmd.ExecuteReader();

                if (reader.Read())
                {
                    lblFullName.Text = System.Web.HttpUtility.HtmlEncode(reader["FullName"].ToString());

                    string fullName = reader["FullName"].ToString();

                    lblInitials.Text = System.Web.HttpUtility.HtmlEncode(GetInitials(fullName));

                    if (reader["DriverID"] != DBNull.Value)
                    {
                        // Driver profile exists

                        pnlProfile.Visible = true;
                        pnlForm.Visible = false;

                        // These three previously wrote to the CREATE form's labels while the
                        // READ-ONLY panel showed Label1/Label2/Label3, which nothing ever set -
                        // so a driver with a profile saw three blank account fields. The
                        // read-only panel now has its own named labels and they are filled here.
                        lblViewEmail.Text = System.Web.HttpUtility.HtmlEncode(reader["Email"].ToString());
                        lblViewPhone.Text = System.Web.HttpUtility.HtmlEncode(reader["PhoneNumber"].ToString());
                        lblViewUsername.Text = System.Web.HttpUtility.HtmlEncode(reader["Username"].ToString());

                        lblLicense.Text = System.Web.HttpUtility.HtmlEncode(reader["LicenseNumber"].ToString());

                        // Both DATE columns are nullable in the schema, so Convert.ToDateTime
                        // on a NULL would have thrown a yellow screen here (spec 1.5).
                        lblExpiry.Text = FormatDate(reader["LicenseExpiryDate"]);
                        lblHireDate.Text = FormatDate(reader["HireDate"]);

                        lblStatus.Text = System.Web.HttpUtility.HtmlEncode(reader["Status"].ToString());
                        lblStatus.CssClass = "badge " + StatusBadgeClass(lblStatus.Text);

                        lblAddress.Text = System.Web.HttpUtility.HtmlEncode(reader["Address"].ToString());
                    }
                    else
                    {
                        // Driver profile does not exist

                        pnlProfile.Visible = false;
                        pnlForm.Visible = true;

                        lblEmail.Text = System.Web.HttpUtility.HtmlEncode(reader["Email"].ToString());
                        lblPhone.Text = System.Web.HttpUtility.HtmlEncode(reader["PhoneNumber"].ToString());
                        lblUsername.Text = System.Web.HttpUtility.HtmlEncode(reader["Username"].ToString());
                    }
                }

                reader.Close();
            }
        }

        /// <summary>Renders a nullable DATE, never throwing on NULL.</summary>
        private static string FormatDate(object value)
        {
            if (value == null || value == DBNull.Value) return "Not recorded";
            return Convert.ToDateTime(value).ToString("dd MMM yyyy");
        }

        /// <summary>Maps a driver status onto one of the theme's badge colours.</summary>
        private static string StatusBadgeClass(string status)
        {
            if (string.IsNullOrEmpty(status)) return "badge-grey";

            switch (status.Trim().ToLowerInvariant())
            {
                case "active":
                case "available":  return "badge-success";
                case "suspended":
                case "inactive":   return "badge-danger";
                case "on leave":   return "badge-warning";
                default:           return "badge-teal";
            }
        }

        private string GetInitials(string fullName)
        {
            if (string.IsNullOrWhiteSpace(fullName))
                return "--";

            string[] names = fullName.Split(' ');

            if (names.Length == 1)
                return names[0].Substring(0, 1).ToUpper();

            return (names[0][0].ToString() +
                    names[names.Length - 1][0].ToString()).ToUpper();
        }

        protected void btnSave_Click1(object sender, EventArgs e)
        {
            if (Session["UserID"] == null)
            {
                Response.Redirect("~/Login.aspx");
                return;
            }

            int userId = Convert.ToInt32(Session["UserID"]);

            using (SqlConnection conn = new SqlConnection(connString))
            {
                string query = @"
                INSERT INTO Drivers
                (
                    UserID,
                    LicenseNumber,
                    LicenseExpiryDate,
                    Address,
                    HireDate,
                    Status
                )
                VALUES
                (
                    @UserID,
                    @LicenseNumber,
                    @ExpiryDate,
                    @Address,
                    GETDATE(),
                    @Status
                )";

                SqlCommand cmd = new SqlCommand(query, conn);

                cmd.Parameters.AddWithValue("@UserID", userId);
                cmd.Parameters.AddWithValue("@LicenseNumber", txtLicense.Text.Trim());
                cmd.Parameters.AddWithValue("@ExpiryDate", txtExpiry.Text);
                cmd.Parameters.AddWithValue("@Address", txtAddress.Text.Trim());
                // Spec 4.3 - HireDate is set by the database (GETDATE()), never typed.
                cmd.Parameters.AddWithValue("@Status", ddlStatus.SelectedValue);

                conn.Open();

                cmd.ExecuteNonQuery();
            }

            lblMessage.Visible = true;
            lblMessage.Text = "Driver profile created successfully.";

            LoadDriverProfile();
        }
    }
}