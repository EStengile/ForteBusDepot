using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace ForteBusDepot.Core.Payments
{
    /// <summary>
    /// The checks a card form makes before anything is sent to a payment provider. The
    /// project has no real provider, so these checks are the whole simulated gateway.
    /// Card numbers and CVVs are never stored; only the brand and last four digits are.
    /// </summary>
    public static class CardValidator
    {
        /// <summary>A test card that is always declined, to demonstrate the "payment declined" flow.</summary>
        public const string DeclineTestCard = "4000000000000002";

        /// <summary>Removes spaces and dashes from a typed card number.</summary>
        public static string Normalise(string number)
        {
            return Regex.Replace(number ?? string.Empty, @"[\s-]", string.Empty);
        }

        /// <summary>Returns null when the details pass, or a message naming what is wrong.</summary>
        public static string Validate(string name, string number, string expiry, string cvv, DateTime today)
        {
            name = Regex.Replace(name ?? string.Empty, @"[\s\u00A0]+", " ").Trim();
            number = Normalise(number);
            expiry = (expiry ?? string.Empty).Trim();
            cvv = (cvv ?? string.Empty).Trim();

            // Letters from any alphabet, with spaces, hyphens, full stops and apostrophes between them.
            if (!Regex.IsMatch(name, @"^\p{L}[\p{L}\p{M} '\u2019.\-]*$") || Regex.Matches(name, @"\p{L}").Count < 2)
                return "Enter the cardholder's name as printed on the card, using letters only (no numbers or symbols).";

            if (!Regex.IsMatch(number, @"^\d{13,19}$") || !PassesLuhn(number))
                return "That card number is not valid. Check the digits and try again.";

            Match m = Regex.Match(expiry, @"^(0[1-9]|1[0-2])\s*/\s*(\d{2})$");
            if (!m.Success)
                return "Enter the expiry date as MM/YY, for example 08/28.";

            int month = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            int year = 2000 + int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
            if (new DateTime(year, month, 1).AddMonths(1) <= today.Date)
                return "This card has expired. Use another card.";

            int cvvLength = BrandOf(number) == "AMEX" ? 4 : 3;
            if (!Regex.IsMatch(cvv, @"^\d{" + cvvLength + "}$"))
                return "Enter the " + cvvLength + "-digit security code (CVV) from the back of the card.";

            return null;
        }

        /// <summary>The check-digit test every card number satisfies (ISO/IEC 7812).</summary>
        public static bool PassesLuhn(string digits)
        {
            if (string.IsNullOrEmpty(digits)) return false;
            int sum = 0;
            bool doubleIt = false;
            for (int i = digits.Length - 1; i >= 0; i--)
            {
                int d = digits[i] - '0';
                if (d < 0 || d > 9) return false;
                if (doubleIt) { d *= 2; if (d > 9) d -= 9; }
                sum += d;
                doubleIt = !doubleIt;
            }
            return sum % 10 == 0;
        }

        public static string BrandOf(string number)
        {
            number = Normalise(number);
            if (number.StartsWith("4", StringComparison.Ordinal)) return "VISA";
            if (Regex.IsMatch(number, @"^(5[1-5]|2[2-7])")) return "MASTERCARD";
            if (Regex.IsMatch(number, @"^3[47]")) return "AMEX";
            return "CARD";
        }

        /// <summary>The only part of a card the system keeps, for example "VISA-1111".</summary>
        public static string Describe(string number)
        {
            number = Normalise(number);
            if (number.Length < 4) throw new ArgumentException("A card number is too short.", "number");
            return BrandOf(number) + "-" + number.Substring(number.Length - 4);
        }
    }
}
