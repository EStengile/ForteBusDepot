using System;
using ForteBusDepot.Core.Security;
using Xunit;

namespace ForteBusDepot.Core.Tests
{
    public class LoginThrottleTests
    {
        private DateTime _now = new DateTime(2026, 11, 1, 8, 0, 0, DateTimeKind.Utc);

        private LoginThrottle Create()
        {
            return new LoginThrottle(3, TimeSpan.FromMinutes(15), TimeSpan.FromMinutes(10), () => _now);
        }

        [Fact]
        public void An_email_is_locked_after_the_maximum_number_of_failures()
        {
            var throttle = Create();
            TimeSpan remaining;

            Assert.False(throttle.RecordFailure("a@b.c"));
            Assert.False(throttle.RecordFailure("a@b.c"));
            Assert.False(throttle.IsLockedOut("a@b.c", out remaining));

            Assert.True(throttle.RecordFailure("a@b.c"));
            Assert.True(throttle.IsLockedOut("a@b.c", out remaining));
            Assert.Equal(TimeSpan.FromMinutes(10), remaining);
        }

        [Fact]
        public void The_lock_ends_after_the_lockout_period()
        {
            var throttle = Create();
            TimeSpan remaining;
            for (int i = 0; i < 3; i++) throttle.RecordFailure("a@b.c");

            _now = _now.AddMinutes(10);
            Assert.False(throttle.IsLockedOut("a@b.c", out remaining));
        }

        [Fact]
        public void Emails_are_matched_ignoring_case_and_spaces()
        {
            var throttle = Create();
            TimeSpan remaining;
            throttle.RecordFailure("A@B.C");
            throttle.RecordFailure(" a@b.c ");
            throttle.RecordFailure("a@B.c");
            Assert.True(throttle.IsLockedOut("a@b.c", out remaining));
        }

        [Fact]
        public void A_successful_sign_in_clears_the_count()
        {
            var throttle = Create();
            TimeSpan remaining;
            throttle.RecordFailure("a@b.c");
            throttle.RecordFailure("a@b.c");
            throttle.RecordSuccess("a@b.c");
            throttle.RecordFailure("a@b.c");
            Assert.False(throttle.IsLockedOut("a@b.c", out remaining));
        }

        [Fact]
        public void Failures_outside_the_window_start_a_new_count()
        {
            var throttle = Create();
            TimeSpan remaining;
            throttle.RecordFailure("a@b.c");
            throttle.RecordFailure("a@b.c");
            _now = _now.AddMinutes(16);
            throttle.RecordFailure("a@b.c");
            Assert.False(throttle.IsLockedOut("a@b.c", out remaining));
        }

        [Fact]
        public void One_email_being_locked_does_not_lock_another()
        {
            var throttle = Create();
            TimeSpan remaining;
            for (int i = 0; i < 3; i++) throttle.RecordFailure("a@b.c");
            Assert.False(throttle.IsLockedOut("someone.else@b.c", out remaining));
        }
    }
}
