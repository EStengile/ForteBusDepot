using System;
using ForteBusDepot.Core.Tickets;
using Xunit;

namespace ForteBusDepot.Core.Tests
{
    public class TicketRulesTests
    {
        [Theory]
        [InlineData(0, "A1")]
        [InlineData(3, "A4")]
        [InlineData(4, "B1")]
        [InlineData(26, "G3")]
        [InlineData(103, "Z4")]
        [InlineData(104, "AA1")]
        [InlineData(108, "AB1")]
        public void Seats_are_labelled_four_to_a_row(int index, string expected)
        {
            Assert.Equal(expected, TicketRules.SeatLabel(index));
        }

        [Fact]
        public void A_negative_seat_index_is_refused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => TicketRules.SeatLabel(-1));
        }

        [Fact]
        public void Reference_combines_the_booking_date_and_ticket_id()
        {
            Assert.Equal("FBD-260828-0417", TicketRules.BuildReference(417, new DateTime(2026, 8, 28)));
            Assert.Equal("FBD-261101-12345", TicketRules.BuildReference(12345, new DateTime(2026, 11, 1)));
        }

        [Theory]
        [InlineData("Neo Dinwayo", "neo  dinwayo", true)]
        [InlineData(" Neo\tDinwayo ", "Neo Dinwayo", true)]
        [InlineData("Neo Dinwayo", "Neo Dinwayo-Smith", false)]
        [InlineData(null, "", true)]
        public void Names_match_ignoring_case_and_spacing(string a, string b, bool expected)
        {
            Assert.Equal(expected, TicketRules.SameName(a, b));
        }
    }
}
