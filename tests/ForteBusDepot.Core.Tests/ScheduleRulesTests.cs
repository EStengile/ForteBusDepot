using System;
using System.Collections.Generic;
using ForteBusDepot.Core.Scheduling;
using Xunit;

namespace ForteBusDepot.Core.Tests
{
    public class ScheduleRulesTests
    {
        private static TimeSpan T(int h, int m) { return new TimeSpan(h, m, 0); }

        [Fact]
        public void Overlapping_trips_clash()
        {
            Assert.True(ScheduleRules.Overlaps(T(8, 0), T(9, 0), T(8, 30), T(9, 30)));
            Assert.True(ScheduleRules.Overlaps(T(8, 0), T(10, 0), T(8, 30), T(9, 0)));
        }

        [Fact]
        public void Back_to_back_trips_do_not_clash()
        {
            // Half-open intervals: a trip ending at 09:00 frees the bus for a 09:00 departure.
            Assert.False(ScheduleRules.Overlaps(T(8, 0), T(9, 0), T(9, 0), T(10, 0)));
            Assert.False(ScheduleRules.Overlaps(T(9, 0), T(10, 0), T(8, 0), T(9, 0)));
        }

        [Fact]
        public void A_trip_with_no_arrival_time_runs_to_the_end_of_the_day()
        {
            Assert.True(ScheduleRules.Overlaps(T(8, 0), null, T(20, 0), T(21, 0)));
            Assert.False(ScheduleRules.Overlaps(T(8, 0), T(9, 0), T(6, 0), T(7, 0)));
        }

        [Fact]
        public void ValidateSlot_refuses_an_arrival_before_departure()
        {
            var now = new DateTime(2026, 11, 2, 7, 0, 0);
            Assert.NotNull(ScheduleRules.ValidateSlot(now.Date, T(9, 0), T(8, 0), now));
            Assert.NotNull(ScheduleRules.ValidateSlot(now.Date, T(9, 0), T(9, 0), now));
        }

        [Fact]
        public void ValidateSlot_refuses_a_departure_in_the_past()
        {
            var now = new DateTime(2026, 11, 2, 10, 0, 0);
            Assert.NotNull(ScheduleRules.ValidateSlot(now.Date, T(9, 0), T(10, 0), now));
            Assert.Null(ScheduleRules.ValidateSlot(now.Date, T(11, 0), T(12, 0), now));
        }

        // 2 November 2026 is a Monday.
        private static readonly DateTime Monday = new DateTime(2026, 11, 2);

        [Fact]
        public void Once_gives_just_the_first_date()
        {
            List<DateTime> dates; string problem;
            Assert.True(ScheduleRules.TryBuildRepeatDates(Monday, null, RepeatPattern.Once, out dates, out problem));
            Assert.Equal(new[] { Monday }, dates);
        }

        [Fact]
        public void Daily_gives_every_date_inclusive()
        {
            List<DateTime> dates; string problem;
            Assert.True(ScheduleRules.TryBuildRepeatDates(Monday, Monday.AddDays(6), RepeatPattern.Daily, out dates, out problem));
            Assert.Equal(7, dates.Count);
        }

        [Fact]
        public void Weekdays_skips_saturday_and_sunday()
        {
            List<DateTime> dates; string problem;
            Assert.True(ScheduleRules.TryBuildRepeatDates(Monday, Monday.AddDays(13), RepeatPattern.Weekdays, out dates, out problem));
            Assert.Equal(10, dates.Count);
            Assert.DoesNotContain(dates, d => d.DayOfWeek == DayOfWeek.Saturday || d.DayOfWeek == DayOfWeek.Sunday);
        }

        [Fact]
        public void Weekly_repeats_on_the_same_weekday()
        {
            List<DateTime> dates; string problem;
            Assert.True(ScheduleRules.TryBuildRepeatDates(Monday, Monday.AddDays(21), RepeatPattern.Weekly, out dates, out problem));
            Assert.Equal(4, dates.Count);
            Assert.All(dates, d => Assert.Equal(DayOfWeek.Monday, d.DayOfWeek));
        }

        [Fact]
        public void A_repeat_needs_an_end_date()
        {
            List<DateTime> dates; string problem;
            Assert.False(ScheduleRules.TryBuildRepeatDates(Monday, null, RepeatPattern.Daily, out dates, out problem));
            Assert.NotNull(problem);
        }

        [Fact]
        public void An_end_date_before_the_start_is_refused()
        {
            List<DateTime> dates; string problem;
            Assert.False(ScheduleRules.TryBuildRepeatDates(Monday, Monday.AddDays(-1), RepeatPattern.Daily, out dates, out problem));
        }

        [Fact]
        public void A_repeat_longer_than_the_maximum_is_refused()
        {
            List<DateTime> dates; string problem;
            Assert.True(ScheduleRules.TryBuildRepeatDates(Monday, Monday.AddDays(ScheduleRules.MaxRepeatDays), RepeatPattern.Daily, out dates, out problem));
            Assert.False(ScheduleRules.TryBuildRepeatDates(Monday, Monday.AddDays(ScheduleRules.MaxRepeatDays + 1), RepeatPattern.Daily, out dates, out problem));
        }

        [Fact]
        public void A_weekday_repeat_over_one_weekend_matches_nothing()
        {
            var saturday = Monday.AddDays(5);
            List<DateTime> dates; string problem;
            Assert.False(ScheduleRules.TryBuildRepeatDates(saturday, saturday.AddDays(1), RepeatPattern.Weekdays, out dates, out problem));
            Assert.NotNull(problem);
        }
    }
}
