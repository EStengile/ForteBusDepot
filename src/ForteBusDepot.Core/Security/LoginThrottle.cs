using System;
using System.Collections.Generic;

namespace ForteBusDepot.Core.Security
{
    /// <summary>
    /// Slows down password guessing. After <see cref="MaxFailures"/> failed sign-ins for the
    /// same email inside <see cref="Window"/>, that email is locked for <see cref="LockoutPeriod"/>.
    /// A successful sign-in clears the count.
    ///
    /// The state is kept in memory, so it resets when the site restarts and is not shared
    /// between servers. That is enough for a single-server deployment; a larger one would
    /// keep the counts in the database or a shared cache.
    /// </summary>
    public sealed class LoginThrottle
    {
        public const int DefaultMaxFailures = 5;

        private readonly object _gate = new object();
        private readonly Dictionary<string, Entry> _entries = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
        private readonly Func<DateTime> _clock;

        public LoginThrottle() : this(DefaultMaxFailures, TimeSpan.FromMinutes(15), TimeSpan.FromMinutes(15), () => DateTime.UtcNow) { }

        public LoginThrottle(int maxFailures, TimeSpan window, TimeSpan lockoutPeriod, Func<DateTime> clock)
        {
            if (maxFailures < 1) throw new ArgumentOutOfRangeException("maxFailures");
            if (clock == null) throw new ArgumentNullException("clock");
            MaxFailures = maxFailures;
            Window = window;
            LockoutPeriod = lockoutPeriod;
            _clock = clock;
        }

        public int MaxFailures { get; private set; }
        public TimeSpan Window { get; private set; }
        public TimeSpan LockoutPeriod { get; private set; }

        /// <summary>True, with the time left, when this email may not try to sign in right now.</summary>
        public bool IsLockedOut(string email, out TimeSpan remaining)
        {
            remaining = TimeSpan.Zero;
            string key = Key(email);
            lock (_gate)
            {
                Entry entry;
                if (!_entries.TryGetValue(key, out entry) || entry.LockedUntil == null) return false;

                DateTime now = _clock();
                if (entry.LockedUntil.Value <= now)
                {
                    _entries.Remove(key);
                    return false;
                }

                remaining = entry.LockedUntil.Value - now;
                return true;
            }
        }

        /// <summary>Records a failed attempt. Returns true when this failure locked the email.</summary>
        public bool RecordFailure(string email)
        {
            string key = Key(email);
            DateTime now = _clock();
            lock (_gate)
            {
                Entry entry;
                if (!_entries.TryGetValue(key, out entry) || now - entry.FirstFailure > Window)
                {
                    entry = new Entry { FirstFailure = now };
                    _entries[key] = entry;
                }

                entry.Failures++;
                if (entry.Failures >= MaxFailures)
                {
                    entry.LockedUntil = now + LockoutPeriod;
                    return true;
                }
                return false;
            }
        }

        public void RecordSuccess(string email)
        {
            lock (_gate) _entries.Remove(Key(email));
        }

        private static string Key(string email)
        {
            return (email ?? string.Empty).Trim();
        }

        private sealed class Entry
        {
            public DateTime FirstFailure;
            public int Failures;
            public DateTime? LockedUntil;
        }
    }
}
