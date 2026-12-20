using System;
using ForteBusDepot.Core.Payments;
using Xunit;

namespace ForteBusDepot.Core.Tests
{
    public class CardValidatorTests
    {
        private static readonly DateTime Today = new DateTime(2026, 11, 15);

        [Theory]
        [InlineData("4111111111111111", true)]
        [InlineData("4111 1111 1111 1111", true)]
        [InlineData("5555555555554444", true)]
        [InlineData("378282246310005", true)]
        [InlineData("4111111111111112", false)]
        [InlineData("", false)]
        [InlineData("abcd", false)]
        public void Luhn_check(string number, bool expected)
        {
            Assert.Equal(expected, CardValidator.PassesLuhn(CardValidator.Normalise(number)));
        }

        [Fact]
        public void Valid_details_pass()
        {
            Assert.Null(CardValidator.Validate("Lindiwe Ngcobo", "4111 1111 1111 1111", "08/28", "123", Today));
        }

        [Theory]
        [InlineData("Zoë O'Neil")]
        [InlineData("Anne-Marie du Plessis")]
        [InlineData("J. R. Tolkien")]
        public void Names_with_accents_apostrophes_and_hyphens_pass(string name)
        {
            Assert.Null(CardValidator.Validate(name, "4111111111111111", "08/28", "123", Today));
        }

        [Theory]
        [InlineData("")]
        [InlineData("A")]
        [InlineData("R2D2")]
        [InlineData("<script>")]
        public void Bad_names_are_refused(string name)
        {
            Assert.NotNull(CardValidator.Validate(name, "4111111111111111", "08/28", "123", Today));
        }

        [Fact]
        public void An_invalid_number_is_refused()
        {
            Assert.NotNull(CardValidator.Validate("Lindiwe Ngcobo", "4111111111111112", "08/28", "123", Today));
        }

        [Theory]
        [InlineData("10/26")]
        [InlineData("13/28")]
        [InlineData("0828")]
        public void Expired_or_malformed_expiry_dates_are_refused(string expiry)
        {
            Assert.NotNull(CardValidator.Validate("Lindiwe Ngcobo", "4111111111111111", expiry, "123", Today));
        }

        [Fact]
        public void A_card_is_valid_until_the_end_of_its_expiry_month()
        {
            Assert.Null(CardValidator.Validate("Lindiwe Ngcobo", "4111111111111111", "11/26", "123", Today));
        }

        [Fact]
        public void Amex_needs_a_four_digit_cvv()
        {
            Assert.NotNull(CardValidator.Validate("Lindiwe Ngcobo", "378282246310005", "08/28", "123", Today));
            Assert.Null(CardValidator.Validate("Lindiwe Ngcobo", "378282246310005", "08/28", "1234", Today));
        }

        [Theory]
        [InlineData("4111111111111111", "VISA")]
        [InlineData("5555555555554444", "MASTERCARD")]
        [InlineData("2223003122003222", "MASTERCARD")]
        [InlineData("378282246310005", "AMEX")]
        [InlineData("6011111111111117", "CARD")]
        public void Brand_is_worked_out_from_the_number(string number, string brand)
        {
            Assert.Equal(brand, CardValidator.BrandOf(number));
        }

        [Fact]
        public void Only_the_brand_and_last_four_digits_are_kept()
        {
            Assert.Equal("VISA-1111", CardValidator.Describe("4111 1111 1111 1111"));
        }
    }
}
