using System;
using System.Globalization;

namespace ForteBusDepot.Core.Tickets
{
    /// <summary>Seat labels and ticket references.</summary>
    public static class TicketRules
    {
        /// <summary>Seats are laid out four to a row: A1-A4, B1-B4, and so on.</summary>
        public const int SeatsPerRow = 4;

        /// <summary>Seat 0 is A1, seat 4 is B1. After row Z come AA, AB and so on.</summary>
        public static string SeatLabel(int zeroBasedIndex)
        {
            if (zeroBasedIndex < 0) throw new ArgumentOutOfRangeException("zeroBasedIndex");

            int row = zeroBasedIndex / SeatsPerRow;
            int seatInRow = (zeroBasedIndex % SeatsPerRow) + 1;

            string rowLabel = string.Empty;
            int remaining = row;
            do
            {
                rowLabel = (char)('A' + (remaining % 26)) + rowLabel;
                remaining = remaining / 26 - 1;
            }
            while (remaining >= 0);

            return rowLabel + seatInRow.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>The human-facing reference, for example FBD-260828-0417.</summary>
        public static string BuildReference(int ticketId, DateTime bookedOn)
        {
            if (ticketId <= 0) throw new ArgumentOutOfRangeException("ticketId");
            return "FBD-" + bookedOn.ToString("yyMMdd", CultureInfo.InvariantCulture)
                 + "-" + ticketId.ToString("0000", CultureInfo.InvariantCulture);
        }

        /// <summary>Two names are the same if they differ only in case or spacing.</summary>
        public static bool SameName(string a, string b)
        {
            return string.Equals(NormaliseName(a), NormaliseName(b), StringComparison.OrdinalIgnoreCase);
        }

        public static string NormaliseName(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return string.Empty;
            return string.Join(" ", value.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries));
        }
    }
}
