using System;
using System.Collections.Generic;
using System.Globalization;

namespace ForteBusDepot.Core.Scheduling
{
    /// <summary>How often a new trip repeats.</summary>
    public enum RepeatPattern
    {
        Once,
        Daily,
        Weekdays,
        Weekly
    }

    /// <summary>
    /// Rules for assigning buses and drivers to trips. The database query in Assign
    /// Schedules uses the same half-open overlap test as <see cref="Overlaps"/>.
    /// </summary>
    public static class ScheduleRules
    {
        /// <summary>A repeating trip may run for at most this many days.</summary>
        public const int MaxRepeatDays = 92;

        /// <summary>A trip with no arrival time is treated as running until the end of the day.</summary>
        public static readonly TimeSpan EndOfDay = new TimeSpan(23, 59, 59);

        /// <summary>
        /// Half-open interval overlap: [start, end) and [otherStart, otherEnd) overlap when
        /// each starts before the other ends. A trip that ends at 10:00 does not clash with
        /// one that starts at 10:00.
        /// </summary>
        public static bool Overlaps(TimeSpan start, TimeSpan? end, TimeSpan otherStart, TimeSpan? otherEnd)
        {
            TimeSpan finish = end ?? EndOfDay;
            TimeSpan otherFinish = otherEnd ?? EndOfDay;
            return start < otherFinish && finish > otherStart;
        }

        /// <summary>
        /// Checks a single trip's times. Returns null when they are fine, or the reason when not.
        /// </summary>
        public static string ValidateSlot(DateTime departureDate, TimeSpan departure, TimeSpan? arrival, DateTime now)
        {
            if (departure < TimeSpan.Zero || departure >= TimeSpan.FromDays(1))
                return "Enter a departure time between 00:00 and 23:59.";

            if (arrival.HasValue && arrival.Value <= departure)
                return "The arrival time must be after the departure time.";

            if (departureDate.Date + departure < now)
                return "The departure date and time cannot be in the past.";

            return null;
        }

        /// <summary>
        /// The dates a repeat produces, starting at <paramref name="first"/>. Returns false,
        /// with the reason, when the settings are out of range or match no dates.
        /// </summary>
        public static bool TryBuildRepeatDates(DateTime first, DateTime? until, RepeatPattern pattern,
                                               out List<DateTime> dates, out string problem)
        {
            dates = new List<DateTime>();
            problem = null;
            first = first.Date;

            if (pattern == RepeatPattern.Once)
            {
                dates.Add(first);
                return true;
            }

            if (until == null)
            {
                problem = "Choose the date the repeat should run until.";
                return false;
            }

            DateTime last = until.Value.Date;
            if (last < first)
            {
                problem = "The repeat-until date cannot be before the first departure date.";
                return false;
            }

            if ((last - first).Days > MaxRepeatDays)
            {
                problem = string.Format(CultureInfo.InvariantCulture,
                    "A repeat can run for at most {0} days. Choose a repeat-until date on or before {1:dd MMM yyyy}.",
                    MaxRepeatDays, first.AddDays(MaxRepeatDays));
                return false;
            }

            for (DateTime day = first; day <= last; day = day.AddDays(1))
            {
                bool include =
                    pattern == RepeatPattern.Daily ||
                    (pattern == RepeatPattern.Weekdays && day.DayOfWeek != DayOfWeek.Saturday && day.DayOfWeek != DayOfWeek.Sunday) ||
                    (pattern == RepeatPattern.Weekly && day.DayOfWeek == first.DayOfWeek);

                if (include) dates.Add(day);
            }

            if (dates.Count == 0)
            {
                problem = "No dates match. A weekday repeat that starts on a weekend needs a "
                        + "repeat-until date that reaches the next Monday.";
                return false;
            }

            return true;
        }
    }
}
