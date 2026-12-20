using System;
using ForteBusDepot.Core.Security;
using Xunit;

namespace ForteBusDepot.Core.Tests
{
    public class TicketSignerTests
    {
        private const string Key = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

        [Fact]
        public void Token_is_twelve_lower_case_hex_characters()
        {
            string token = new TicketSigner(Key).BuildToken(1, 1);
            Assert.Matches("^[0-9a-f]{12}$", token);
        }

        [Fact]
        public void Token_matches_the_value_the_demo_data_script_computes_in_SQL()
        {
            // database/03_demo_data.sql computes the same HMAC in T-SQL; these values
            // were produced by that script with this key.
            var signer = new TicketSigner(Key);
            Assert.Equal("2560d406dd54", signer.BuildToken(1, 1));
            Assert.Equal("0bd67c8bfb5e", signer.BuildToken(2, 1));
            Assert.Equal("0f39323ec3b7", signer.BuildToken(3, 2));
        }

        [Fact]
        public void A_genuine_token_validates()
        {
            var signer = new TicketSigner(Key);
            Assert.True(signer.TokenMatches(41, 7, signer.BuildToken(41, 7)));
        }

        [Fact]
        public void A_token_for_another_ticket_or_trip_is_rejected()
        {
            var signer = new TicketSigner(Key);
            string token = signer.BuildToken(41, 7);
            Assert.False(signer.TokenMatches(42, 7, token));
            Assert.False(signer.TokenMatches(41, 8, token));
        }

        [Fact]
        public void A_token_signed_with_another_key_is_rejected()
        {
            string forged = new TicketSigner(new string('x', 40)).BuildToken(41, 7);
            Assert.False(new TicketSigner(Key).TokenMatches(41, 7, forged));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("000000000000")]
        [InlineData("2560d406dd5")]
        public void Missing_or_wrong_tokens_are_rejected(string presented)
        {
            Assert.False(new TicketSigner(Key).TokenMatches(1, 1, presented));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("too-short")]
        public void A_short_key_is_refused(string key)
        {
            Assert.Throws<ArgumentException>(() => new TicketSigner(key));
        }
    }
}
