using ForteBusDepot.Core.Access;
using Xunit;

namespace ForteBusDepot.Core.Tests
{
    public class RoleRulesTests
    {
        [Theory]
        [InlineData("System Administrator", UserRole.SystemAdministrator)]
        [InlineData("Administrator", UserRole.SystemAdministrator)]
        [InlineData("DepotManager", UserRole.SystemAdministrator)]
        [InlineData("Ticketing Staff", UserRole.SystemAdministrator)]
        [InlineData("BusDriver", UserRole.BusDriver)]
        [InlineData("bus driver", UserRole.BusDriver)]
        [InlineData("Maintenance", UserRole.MaintenanceStaff)]
        [InlineData("Maintenance Staff", UserRole.MaintenanceStaff)]
        [InlineData("Passenger", UserRole.Passenger)]
        [InlineData("Superuser", UserRole.Unknown)]
        [InlineData("", UserRole.Unknown)]
        [InlineData(null, UserRole.Unknown)]
        public void Role_names_are_parsed_ignoring_case_and_punctuation(string name, UserRole expected)
        {
            Assert.Equal(expected, RoleRules.Parse(name));
        }

        [Theory]
        [InlineData(UserRole.SystemAdministrator, "AdminPages/AdminDashboard.aspx")]
        [InlineData(UserRole.BusDriver, "BusDriver/DriverDashboard.aspx")]
        [InlineData(UserRole.MaintenanceStaff, "MaintenanceStaffPages/Dashboard.aspx")]
        [InlineData(UserRole.Passenger, "PassengerPages/Home.aspx")]
        [InlineData(UserRole.Unknown, null)]
        public void Each_role_lands_on_its_own_dashboard(UserRole role, string expected)
        {
            Assert.Equal(expected, RoleRules.DashboardUrl(role));
        }

        [Theory]
        [InlineData("~/AdminPages/ManageUsers.aspx")]
        [InlineData("~/DepotManager/AssignSchedules.aspx")]
        [InlineData("~/TicketingStaffPages/SellTicket.aspx")]
        [InlineData("~/MasterPages/Settings.aspx")]
        public void Only_the_administrator_reaches_the_admin_folders(string path)
        {
            Assert.True(RoleRules.CanAccessPath(UserRole.SystemAdministrator, path));
            Assert.False(RoleRules.CanAccessPath(UserRole.BusDriver, path));
            Assert.False(RoleRules.CanAccessPath(UserRole.MaintenanceStaff, path));
            Assert.False(RoleRules.CanAccessPath(UserRole.Passenger, path));
        }

        [Theory]
        [InlineData(UserRole.BusDriver, "~/BusDriver/MySchedule.aspx")]
        [InlineData(UserRole.MaintenanceStaff, "~/MaintenanceStaffPages/BusCondition.aspx")]
        [InlineData(UserRole.Passenger, "~/PassengerPages/BookTicket.aspx")]
        public void Each_role_reaches_its_own_folder(UserRole role, string path)
        {
            Assert.True(RoleRules.CanAccessPath(role, path));
        }

        [Fact]
        public void The_administrator_cannot_open_another_role_s_pages()
        {
            // Those pages read the driver's or passenger's own records from the session.
            Assert.False(RoleRules.CanAccessPath(UserRole.SystemAdministrator, "~/BusDriver/MySchedule.aspx"));
            Assert.False(RoleRules.CanAccessPath(UserRole.SystemAdministrator, "~/PassengerPages/BookTicket.aspx"));
        }

        [Theory]
        [InlineData("~/ADMINPAGES/ManageUsers.aspx")]
        [InlineData("/adminpages/manageusers.aspx")]
        public void Folder_checks_ignore_case(string path)
        {
            Assert.False(RoleRules.CanAccessPath(UserRole.Passenger, path));
        }

        [Theory]
        [InlineData("~/PassengerPages/../AdminPages/ManageUsers.aspx")]
        [InlineData("~/PassengerPages\\..\\AdminPages\\ManageUsers.aspx")]
        public void Path_tricks_are_refused(string path)
        {
            Assert.False(RoleRules.CanAccessPath(UserRole.Passenger, path));
        }

        [Fact]
        public void An_unknown_role_reaches_nothing()
        {
            Assert.False(RoleRules.CanAccessPath(UserRole.Unknown, "~/Default.aspx"));
        }

        [Fact]
        public void Root_pages_are_open_to_every_signed_in_role()
        {
            Assert.True(RoleRules.CanAccessPath(UserRole.Passenger, "~/Default.aspx"));
            Assert.True(RoleRules.CanAccessPath(UserRole.BusDriver, "~/Login.aspx"));
        }
    }
}
