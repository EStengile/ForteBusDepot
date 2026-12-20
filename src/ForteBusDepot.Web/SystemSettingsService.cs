using System;
using System.Configuration;
using System.Data.SqlClient;
using ForteBusDepot.Core.Access;
using System.Globalization;
using System.Web;
using System.Web.Caching;

namespace ForteBusDepot.Web
{
    /// <summary>
    /// Reads the one row of dbo.SystemSettings and says what each value means.
    ///
    /// NOVEMBER 2026 - THE SETTINGS NOW DO SOMETHING
    /// ---------------------------------------------
    /// Settings.aspx saved five values, but only DefaultTicketPrice was ever read
    /// (by TicketService). The other four were stored and ignored, so choosing
    /// "Offline" changed nothing. They are now used:
    ///
    ///   SystemName, SupportEmail, ContactNumber
    ///       shown as the depot details on PassengerPages/Contact.aspx.
    ///
    ///   SystemStatus
    ///       Active       everyone may sign in and passengers may register.
    ///       Maintenance  passengers may not sign in or register; depot staff
    ///                    (System Administrator, Bus Driver, Maintenance Staff)
    ///                    carry on working.
    ///       Offline      only the System Administrator may sign in, so the
    ///                    system can be switched back on.
    ///   The rule is applied at sign-in (Login.aspx.cs), at registration
    ///   (Register.aspx.cs) and on every page request (Global.asax.cs), so a user
    ///   who was already signed in when the status changed is signed out on their
    ///   next page.
    ///
    /// The row is cached for 30 seconds because Global.asax reads it on every page
    /// request. Settings.aspx clears the cache when it saves, so a change made there
    /// takes effect at once.
    /// </summary>
    public static class SystemSettingsService
    {
        public const string StatusActive = "Active";
        public const string StatusMaintenance = "Maintenance";
        public const string StatusOffline = "Offline";

        private const string CacheKey = "Forte.SystemSettings";
        private static readonly TimeSpan CacheFor = TimeSpan.FromSeconds(30);

        /// <summary>The values used when SystemSettings has no row yet.</summary>
        private const string DefaultName = "Forte Bus Depot";
        private const string DefaultEmail = "support@fortedepot.co.za";
        private const string DefaultPhone = "0800 367 838";

        public sealed class Values
        {
            public string SystemName;
            public string SupportEmail;
            public string ContactNumber;
            public decimal? DefaultTicketPrice;
            public string SystemStatus;
        }

        /// <summary>The current settings. Never null; falls back to the defaults.</summary>
        public static Values Get()
        {
            var cached = HttpRuntime.Cache[CacheKey] as Values;
            if (cached != null) return cached;

            Values values = Load();
            HttpRuntime.Cache.Insert(CacheKey, values, null,
                DateTime.UtcNow.Add(CacheFor), Cache.NoSlidingExpiration);
            return values;
        }

        /// <summary>Called by Settings.aspx after a save, so the change applies at once.</summary>
        public static void ClearCache()
        {
            HttpRuntime.Cache.Remove(CacheKey);
        }

        private static Values Load()
        {
            var values = new Values
            {
                SystemName = DefaultName,
                SupportEmail = DefaultEmail,
                ContactNumber = DefaultPhone,
                DefaultTicketPrice = null,
                SystemStatus = StatusActive
            };

            try
            {
                using (var con = new SqlConnection(
                    ConfigurationManager.ConnectionStrings["ForteBusDB"].ConnectionString))
                using (var cmd = new SqlCommand(@"
                    SELECT TOP (1) SystemName, SupportEmail, ContactNumber,
                                   DefaultTicketPrice, SystemStatus
                    FROM   SystemSettings
                    ORDER BY SettingID", con))
                {
                    con.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            values.SystemName = TextOr(reader["SystemName"], DefaultName);
                            values.SupportEmail = TextOr(reader["SupportEmail"], DefaultEmail);
                            values.ContactNumber = TextOr(reader["ContactNumber"], DefaultPhone);
                            values.DefaultTicketPrice = reader["DefaultTicketPrice"] == DBNull.Value
                                ? (decimal?)null
                                : Convert.ToDecimal(reader["DefaultTicketPrice"], CultureInfo.InvariantCulture);
                            values.SystemStatus = NormaliseStatus(Convert.ToString(reader["SystemStatus"]));
                        }
                    }
                }
            }
            catch (SqlException)
            {
                // A database that cannot be read must not lock everybody out: the
                // defaults (status Active) are used, and the page that needs the
                // database will report its own error.
            }

            return values;
        }

        /// <summary>Maps the stored value onto one of the three statuses; anything unknown is Active.</summary>
        public static string NormaliseStatus(string status)
        {
            string text = (status ?? string.Empty).Trim();
            if (text.StartsWith("Maintenance", StringComparison.OrdinalIgnoreCase)) return StatusMaintenance;
            if (text.Equals(StatusOffline, StringComparison.OrdinalIgnoreCase)) return StatusOffline;
            return StatusActive;
        }

        /// <summary>
        /// True when a user with this role may use the system under the current status.
        /// </summary>
        public static bool AllowsRole(string roleName)
        {
            return SystemStatusRules.AllowsRole(Get().SystemStatus, RoleRules.Parse(roleName));
        }

        /// <summary>True when passengers may create accounts (status Active only).</summary>
        public static bool RegistrationOpen()
        {
            return SystemStatusRules.RegistrationOpen(Get().SystemStatus);
        }

        /// <summary>The sentence shown to someone the current status keeps out.</summary>
        public static string ClosedMessage()
        {
            Values values = Get();
            string contact = " For help, contact " + values.SupportEmail + " or " + values.ContactNumber + ".";

            return values.SystemStatus == StatusOffline
                ? values.SystemName + " is offline at the moment. Please try again later." + contact
                : values.SystemName + " is undergoing maintenance. Passenger services are paused; please try again later." + contact;
        }

        private static string TextOr(object value, string fallback)
        {
            string text = value == null || value == DBNull.Value ? null : Convert.ToString(value).Trim();
            return string.IsNullOrEmpty(text) ? fallback : text;
        }
    }
}
