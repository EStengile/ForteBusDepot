using System;
using System.Text.RegularExpressions;

namespace ForteBusDepot.Core.Access
{
    /// <summary>The four kinds of user the system knows.</summary>
    public enum UserRole
    {
        Unknown = 0,
        SystemAdministrator,
        BusDriver,
        MaintenanceStaff,
        Passenger
    }

    /// <summary>
    /// Role-based access rules: which role a role name means, where each role lands after
    /// signing in, and which folders of the site each role may open.
    ///
    /// The original project had separate Administrator, Depot Manager and Ticketing Staff
    /// roles. They were merged into one System Administrator, so the old role names are
    /// still accepted and mean System Administrator.
    /// </summary>
    public static class RoleRules
    {
        /// <summary>Turns a role name from the database into a role, ignoring case, spaces and punctuation.</summary>
        public static UserRole Parse(string roleName)
        {
            string key = Regex.Replace(roleName ?? string.Empty, "[^A-Za-z0-9]", string.Empty).ToLowerInvariant();
            switch (key)
            {
                case "systemadministrator":
                case "administrator":
                case "admin":
                case "depotmanager":
                case "ticketingstaff":
                    return UserRole.SystemAdministrator;

                case "busdriver":
                case "driver":
                    return UserRole.BusDriver;

                case "maintenance":
                case "maintenancestaff":
                    return UserRole.MaintenanceStaff;

                case "passenger":
                    return UserRole.Passenger;

                default:
                    return UserRole.Unknown;
            }
        }

        /// <summary>The page a role lands on after signing in, relative to the site root, or null for an unknown role.</summary>
        public static string DashboardUrl(UserRole role)
        {
            switch (role)
            {
                case UserRole.SystemAdministrator: return "AdminPages/AdminDashboard.aspx";
                case UserRole.BusDriver:           return "BusDriver/DriverDashboard.aspx";
                case UserRole.MaintenanceStaff:    return "MaintenanceStaffPages/Dashboard.aspx";
                case UserRole.Passenger:           return "PassengerPages/Home.aspx";
                default:                           return null;
            }
        }

        public static string DisplayName(UserRole role)
        {
            switch (role)
            {
                case UserRole.SystemAdministrator: return "System Administrator";
                case UserRole.BusDriver:           return "Bus Driver";
                case UserRole.MaintenanceStaff:    return "Maintenance Staff";
                case UserRole.Passenger:           return "Passenger";
                default:                           return "Unknown";
            }
        }

        /// <summary>
        /// Folder-level authorisation for a signed-in user. <paramref name="appRelativePath"/>
        /// is a path such as "~/BusDriver/MySchedule.aspx". An unknown role may open nothing.
        /// Pages in the site root (home, sign-in, registration) are open to every role.
        /// </summary>
        public static bool CanAccessPath(UserRole role, string appRelativePath)
        {
            if (role == UserRole.Unknown) return false;

            string path = (appRelativePath ?? string.Empty).TrimStart('~', '/').ToLowerInvariant();

            // Path tricks such as "passengerpages/../adminpages/x.aspx" never reach a page.
            if (path.Contains("..") || path.Contains("\\")) return false;

            if (path.StartsWith("adminpages/", StringComparison.Ordinal) ||
                path.StartsWith("masterpages/", StringComparison.Ordinal) ||
                path.StartsWith("depotmanager/", StringComparison.Ordinal) ||
                path.StartsWith("ticketingstaffpages/", StringComparison.Ordinal))
                return role == UserRole.SystemAdministrator;

            if (path.StartsWith("busdriver/", StringComparison.Ordinal))             return role == UserRole.BusDriver;
            if (path.StartsWith("maintenancestaffpages/", StringComparison.Ordinal)) return role == UserRole.MaintenanceStaff;
            if (path.StartsWith("passengerpages/", StringComparison.Ordinal))        return role == UserRole.Passenger;

            return true;
        }
    }
}
