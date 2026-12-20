using ForteBusDepot.Core.Access;
using Xunit;

namespace ForteBusDepot.Core.Tests
{
    public class SystemStatusRulesTests
    {
        [Theory]
        [InlineData(UserRole.SystemAdministrator)]
        [InlineData(UserRole.BusDriver)]
        [InlineData(UserRole.MaintenanceStaff)]
        [InlineData(UserRole.Passenger)]
        public void Active_lets_every_role_in(UserRole role)
        {
            Assert.True(SystemStatusRules.AllowsRole(SystemStatusRules.Active, role));
        }

        [Fact]
        public void Maintenance_keeps_only_passengers_out()
        {
            Assert.False(SystemStatusRules.AllowsRole(SystemStatusRules.Maintenance, UserRole.Passenger));
            Assert.True(SystemStatusRules.AllowsRole(SystemStatusRules.Maintenance, UserRole.BusDriver));
            Assert.True(SystemStatusRules.AllowsRole(SystemStatusRules.Maintenance, UserRole.MaintenanceStaff));
            Assert.True(SystemStatusRules.AllowsRole(SystemStatusRules.Maintenance, UserRole.SystemAdministrator));
        }

        [Fact]
        public void Offline_lets_only_the_administrator_in()
        {
            Assert.True(SystemStatusRules.AllowsRole(SystemStatusRules.Offline, UserRole.SystemAdministrator));
            Assert.False(SystemStatusRules.AllowsRole(SystemStatusRules.Offline, UserRole.BusDriver));
            Assert.False(SystemStatusRules.AllowsRole(SystemStatusRules.Offline, UserRole.MaintenanceStaff));
            Assert.False(SystemStatusRules.AllowsRole(SystemStatusRules.Offline, UserRole.Passenger));
        }

        [Fact]
        public void An_unknown_role_is_never_let_in()
        {
            Assert.False(SystemStatusRules.AllowsRole(SystemStatusRules.Active, UserRole.Unknown));
        }

        [Theory]
        [InlineData("Active", true)]
        [InlineData("active", true)]
        [InlineData(null, true)]
        [InlineData("Maintenance", false)]
        [InlineData("Offline", false)]
        public void Registration_is_open_only_while_active(string status, bool expected)
        {
            Assert.Equal(expected, SystemStatusRules.RegistrationOpen(status));
        }
    }
}
