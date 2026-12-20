using System.Configuration;

namespace ForteBusDepot.Web
{
    /// <summary>
    /// The one place that knows the database connection string.
    /// A per-machine override can be set in the git-ignored Web.secrets.config
    /// (appSettings key "ConnectionStrings:ForteBusDB"), e.g. to use SQL Server Express
    /// instead of the LocalDB default in Web.config.
    /// </summary>
    public static class DbConfig
    {
        private const string Name = "ForteBusDB";
        private const string OverrideKey = "ConnectionStrings:ForteBusDB";

        public static string ConnectionString
        {
            get
            {
                string overrideValue = ConfigurationManager.AppSettings[OverrideKey];
                if (!string.IsNullOrWhiteSpace(overrideValue))
                    return overrideValue;

                var setting = ConfigurationManager.ConnectionStrings[Name];
                if (setting == null)
                    throw new ConfigurationErrorsException(
                        "Connection string '" + Name + "' is missing. See README.md > Getting started.");
                return setting.ConnectionString;
            }
        }
    }
}
