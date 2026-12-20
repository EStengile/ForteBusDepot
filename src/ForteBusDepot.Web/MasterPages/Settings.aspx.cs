using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Text.RegularExpressions;

namespace ForteBusDepot.Web.MasterPages
{
    /// <summary>
    /// System Settings - the one row of dbo.SystemSettings.
    ///
    /// NOVEMBER 2026
    /// -------------
    /// Only the default ticket price used to have any effect. Every value is now read
    /// somewhere (see SystemSettingsService for what each one does), so this page:
    ///   * validates before saving: a system name, a valid support email, and a
    ///     ticket price that is a number greater than zero (the price used to be sent
    ///     to the database as raw text, so "R120" failed with an error page);
    ///   * clears the settings cache after saving, so the change applies at once;
    ///   * records the change in the audit log;
    ///   * explains on screen what each system status does.
    /// </summary>
    public partial class Settings : System.Web.UI.Page
    {
        private static readonly Regex EmailPattern =
            new Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

        private static string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                try { LoadSettings(); }
                catch (SqlException) { ShowMessage("The settings could not be loaded. Check the database connection.", false); }
            }
        }

        private void LoadSettings()
        {
            using (var con = new SqlConnection(ConnectionString))
            using (var cmd = new SqlCommand(@"
                SELECT TOP (1) SystemName, SupportEmail, ContactNumber, DefaultTicketPrice, SystemStatus
                FROM   SystemSettings
                ORDER BY SettingID", con))
            {
                con.Open();
                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    if (!dr.Read()) return;

                    txtSystemName.Text = Convert.ToString(dr["SystemName"]);
                    txtEmail.Text = Convert.ToString(dr["SupportEmail"]);
                    txtPhone.Text = Convert.ToString(dr["ContactNumber"]);
                    txtPrice.Text = dr["DefaultTicketPrice"] == DBNull.Value
                        ? string.Empty
                        : Convert.ToDecimal(dr["DefaultTicketPrice"], CultureInfo.InvariantCulture)
                                 .ToString("0.00", CultureInfo.InvariantCulture);

                    string status = SystemSettingsService.NormaliseStatus(Convert.ToString(dr["SystemStatus"]));
                    if (ddlStatus.Items.FindByValue(status) != null) ddlStatus.SelectedValue = status;
                }
            }
        }

        protected void btnSave_Click(object sender, EventArgs e)
        {
            string name = txtSystemName.Text.Trim();
            string email = txtEmail.Text.Trim();
            string phone = txtPhone.Text.Trim();
            string status = SystemSettingsService.NormaliseStatus(ddlStatus.SelectedValue);

            // ---------- Validation ----------
            if (name.Length == 0)
            { ShowMessage("Enter the system name. It is shown to passengers on Contact Depot.", false); return; }

            if (!EmailPattern.IsMatch(email))
            { ShowMessage("Enter a valid support email address, for example support@fortedepot.co.za.", false); return; }

            if (phone.Length == 0)
            { ShowMessage("Enter the contact number. It is shown to passengers on Contact Depot.", false); return; }

            decimal price;
            if (!TryParsePrice(txtPrice.Text, out price) || price <= 0)
            { ShowMessage("Enter the default ticket price as a number greater than zero, for example 10.00.", false); return; }

            if (name.Length > 100) name = name.Substring(0, 100);
            if (email.Length > 100) email = email.Substring(0, 100);
            if (phone.Length > 20) phone = phone.Substring(0, 20);

            // ---------- Save ----------
            try
            {
                using (var con = new SqlConnection(ConnectionString))
                using (var cmd = new SqlCommand(@"
                    IF EXISTS (SELECT 1 FROM SystemSettings)
                        UPDATE SystemSettings
                           SET SystemName = @Name, SupportEmail = @Email, ContactNumber = @Phone,
                               DefaultTicketPrice = @Price, SystemStatus = @Status
                    ELSE
                        INSERT INTO SystemSettings
                               (SystemName, SupportEmail, ContactNumber, DefaultTicketPrice, SystemStatus)
                        VALUES (@Name, @Email, @Phone, @Price, @Status);", con))
                {
                    cmd.Parameters.Add("@Name", SqlDbType.VarChar, 100).Value = name;
                    cmd.Parameters.Add("@Email", SqlDbType.VarChar, 100).Value = email;
                    cmd.Parameters.Add("@Phone", SqlDbType.VarChar, 20).Value = phone;
                    var priceParam = cmd.Parameters.Add("@Price", SqlDbType.Decimal);
                    priceParam.Precision = 10;
                    priceParam.Scale = 2;
                    priceParam.Value = price;
                    cmd.Parameters.Add("@Status", SqlDbType.VarChar, 50).Value = status;

                    con.Open();
                    cmd.ExecuteNonQuery();
                }
            }
            catch (SqlException)
            {
                ShowMessage("The settings could not be saved. Please try again.", false);
                return;
            }

            SystemSettingsService.ClearCache();
            AuditLog.Write("Updated system settings (status " + status + ", ticket price R"
                           + price.ToString("0.00", CultureInfo.InvariantCulture) + ")");

            txtPrice.Text = price.ToString("0.00", CultureInfo.InvariantCulture);
            ShowMessage(status == SystemSettingsService.StatusActive
                ? "Settings updated successfully."
                : "Settings updated successfully. The system is now in " + ddlStatus.SelectedItem.Text
                  + ", so some users cannot sign in until you set it back to Active.", true);
        }

        /// <summary>Accepts 10, 10.50, 10,50 and R10.50.</summary>
        private static bool TryParsePrice(string text, out decimal price)
        {
            string clean = (text ?? string.Empty).Trim().TrimStart('R', 'r').Trim().Replace(" ", string.Empty);
            clean = clean.Replace(',', '.');
            return decimal.TryParse(clean, NumberStyles.Number, CultureInfo.InvariantCulture, out price);
        }

        private void ShowMessage(string message, bool success)
        {
            lblMsg.Text = Server.HtmlEncode(message);
            lblMsg.ForeColor = success
                ? System.Drawing.Color.FromArgb(46, 184, 122)
                : System.Drawing.Color.FromArgb(232, 184, 75);
        }
    }
}
