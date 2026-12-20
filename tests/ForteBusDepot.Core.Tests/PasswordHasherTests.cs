using ForteBusDepot.Core.Security;
using Xunit;

namespace ForteBusDepot.Core.Tests
{
    public class PasswordHasherTests
    {
        [Fact]
        public void Hash_then_verify_with_the_same_password_succeeds()
        {
            string hash = PasswordHasher.Hash("Demo@1234");
            Assert.True(PasswordHasher.Verify("Demo@1234", hash));
        }

        [Fact]
        public void Verify_with_a_different_password_fails()
        {
            string hash = PasswordHasher.Hash("Demo@1234");
            Assert.False(PasswordHasher.Verify("demo@1234", hash));
        }

        [Fact]
        public void The_same_password_gets_a_different_salt_each_time()
        {
            Assert.NotEqual(PasswordHasher.Hash("Demo@1234"), PasswordHasher.Hash("Demo@1234"));
        }

        [Fact]
        public void Hash_uses_the_documented_format()
        {
            string[] parts = PasswordHasher.Hash("Demo@1234").Split('$');
            Assert.Equal(4, parts.Length);
            Assert.Equal("PBKDF2", parts[0]);
            Assert.Equal(PasswordHasher.Iterations.ToString(), parts[1]);
        }

        [Fact]
        public void A_plain_text_password_in_the_database_is_never_accepted()
        {
            // The university version compared plain text as a fallback. That is gone.
            Assert.False(PasswordHasher.Verify("Password@1", "Password@1"));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("PBKDF2$")]
        [InlineData("PBKDF2$abc$salt$hash")]
        [InlineData("PBKDF2$100000$not-base64!$also-not")]
        [InlineData("PBKDF2$0$AAAA$AAAA")]
        public void Malformed_stored_values_fail_without_throwing(string stored)
        {
            Assert.False(PasswordHasher.Verify("anything", stored));
        }

        [Fact]
        public void The_seeded_demo_hash_matches_the_documented_demo_password()
        {
            const string seeded = "PBKDF2$100000$0t6pg/xhD7bU5E86Kk/l0A==$E6YOcVbylVohh61xvUNor+V/r46r09vBBghaDakLr+0=";
            Assert.True(PasswordHasher.Verify("Demo@1234", seeded));
        }

        [Fact]
        public void FixedTimeEquals_compares_length_and_content()
        {
            Assert.True(PasswordHasher.FixedTimeEquals(new byte[] { 1, 2 }, new byte[] { 1, 2 }));
            Assert.False(PasswordHasher.FixedTimeEquals(new byte[] { 1, 2 }, new byte[] { 1, 3 }));
            Assert.False(PasswordHasher.FixedTimeEquals(new byte[] { 1, 2 }, new byte[] { 1, 2, 3 }));
            Assert.False(PasswordHasher.FixedTimeEquals(null, new byte[] { 1 }));
        }
    }
}
