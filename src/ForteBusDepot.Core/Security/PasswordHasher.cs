using System;
using System.Security.Cryptography;

namespace ForteBusDepot.Core.Security
{
    /// <summary>
    /// Salted PBKDF2-HMAC-SHA256 password hashing. A stored value looks like
    /// <c>PBKDF2$100000$&lt;salt&gt;$&lt;hash&gt;</c>, so the iteration count can be raised later
    /// without breaking existing accounts.
    /// </summary>
    public static class PasswordHasher
    {
        /// <summary>Shortest password accepted anywhere in the system.</summary>
        public const int MinimumLength = 8;

        public const int Iterations = 100000;
        private const int SaltSize = 16;
        private const int HashSize = 32;
        private const string Prefix = "PBKDF2$";

        public static string Hash(string password)
        {
            if (string.IsNullOrEmpty(password)) throw new ArgumentException("A password is required.", "password");

            var salt = new byte[SaltSize];
            using (var random = RandomNumberGenerator.Create()) random.GetBytes(salt);

            using (var derive = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256))
                return Prefix + Iterations + "$" + Convert.ToBase64String(salt) + "$" + Convert.ToBase64String(derive.GetBytes(HashSize));
        }

        /// <summary>
        /// True only when <paramref name="storedValue"/> is a PBKDF2 hash of <paramref name="password"/>.
        /// Anything that is not in the PBKDF2 format (for example a plain-text password left in
        /// the database) is rejected rather than compared.
        /// </summary>
        public static bool Verify(string password, string storedValue)
        {
            if (string.IsNullOrEmpty(password) || !IsHashed(storedValue)) return false;

            string[] parts = storedValue.Split('$');
            int iterations;
            if (parts.Length != 4 || !int.TryParse(parts[1], out iterations) || iterations < 1) return false;

            try
            {
                byte[] salt = Convert.FromBase64String(parts[2]);
                byte[] expected = Convert.FromBase64String(parts[3]);
                if (salt.Length == 0 || expected.Length == 0) return false;

                using (var derive = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256))
                    return FixedTimeEquals(derive.GetBytes(expected.Length), expected);
            }
            catch (FormatException)
            {
                return false;
            }
        }

        /// <summary>True when the stored value is in the PBKDF2 format this class writes.</summary>
        public static bool IsHashed(string storedValue)
        {
            return !string.IsNullOrEmpty(storedValue) && storedValue.StartsWith(Prefix, StringComparison.Ordinal);
        }

        /// <summary>Compares every byte, so the time taken does not reveal where two values differ.</summary>
        public static bool FixedTimeEquals(byte[] left, byte[] right)
        {
            if (left == null || right == null) return false;
            uint diff = (uint)(left.Length ^ right.Length);
            for (int i = 0; i < left.Length && i < right.Length; i++) diff |= (uint)(left[i] ^ right[i]);
            return diff == 0;
        }
    }
}
