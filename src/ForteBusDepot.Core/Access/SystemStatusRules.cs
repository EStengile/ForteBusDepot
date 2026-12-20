using System;

namespace ForteBusDepot.Core.Access
{
    /// <summary>
    /// The system status an administrator sets under Settings, and who it lets in:
    /// Active lets everyone in, Maintenance keeps passengers out, and Offline keeps out
    /// everyone except the System Administrator.
    /// </summary>
    public static class SystemStatusRules
    {
        public const string Active = "Active";
        public const string Maintenance = "Maintenance";
        public const string Offline = "Offline";

        public static bool AllowsRole(string status, UserRole role)
        {
            if (role == UserRole.Unknown) return false;

            if (string.Equals(status, Offline, StringComparison.OrdinalIgnoreCase))
                return role == UserRole.SystemAdministrator;

            if (string.Equals(status, Maintenance, StringComparison.OrdinalIgnoreCase))
                return role != UserRole.Passenger;

            return true;
        }

        /// <summary>Passengers may create accounts only while the system is Active.</summary>
        public static bool RegistrationOpen(string status)
        {
            return string.IsNullOrEmpty(status) || string.Equals(status, Active, StringComparison.OrdinalIgnoreCase);
        }
    }
}
