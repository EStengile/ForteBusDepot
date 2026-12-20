using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace ForteBusDepot.Core.Security
{
    /// <summary>
    /// Signs a ticket so the QR code on a boarding pass cannot be invented. The token is a
    /// truncated HMAC-SHA256 of "ticketId:scheduleId" under a secret key. Twelve hex
    /// characters (48 bits) is plenty here, because the pass is also single-use.
    /// </summary>
    public sealed class TicketSigner
    {
        /// <summary>The shortest signing key accepted, in characters.</summary>
        public const int MinimumKeyLength = 32;

        private const int TokenBytes = 6;
        private readonly byte[] _key;

        public TicketSigner(string key)
        {
            if (string.IsNullOrWhiteSpace(key) || key.Length < MinimumKeyLength)
                throw new ArgumentException("The ticket signing key must be at least " + MinimumKeyLength + " characters long.", "key");
            _key = Encoding.UTF8.GetBytes(key);
        }

        public string BuildToken(int ticketId, int scheduleId)
        {
            string payload = ticketId.ToString(CultureInfo.InvariantCulture) + ":" + scheduleId.ToString(CultureInfo.InvariantCulture);
            using (var hmac = new HMACSHA256(_key))
            {
                byte[] hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
                var text = new StringBuilder(TokenBytes * 2);
                for (int i = 0; i < TokenBytes; i++) text.Append(hash[i].ToString("x2", CultureInfo.InvariantCulture));
                return text.ToString();
            }
        }

        /// <summary>Constant-time check of a presented token.</summary>
        public bool TokenMatches(int ticketId, int scheduleId, string presented)
        {
            if (string.IsNullOrEmpty(presented)) return false;
            byte[] expected = Encoding.ASCII.GetBytes(BuildToken(ticketId, scheduleId));
            byte[] actual = Encoding.ASCII.GetBytes(presented.Trim().ToLowerInvariant());
            return PasswordHasher.FixedTimeEquals(expected, actual);
        }
    }
}
