using Xunit;

namespace Marv.Plugins.IdleRpg.Tests;

public class DESCryptTests
{
    [Theory]
    [InlineData("password", "ab", "abJnggxhB/yWI")]
    [InlineData("test", "AB", "ABwOg1D2JDxIQ")]
    [InlineData("", "xx", "xx95eIq3U1EUg")]
    [InlineData("hello", "sa", "saPPmoXIbs91M")]
    public void Crypt_MatchesUnixCrypt(string password, string salt, string expected)
    {
        Assert.Equal(expected, DESCrypt.Crypt(password, salt));
    }

    [Fact]
    public void Crypt_PasswordVerifiesAgainstOwnHash()
    {
        var hash = DESCrypt.Crypt("mypassword", "XY");
        Assert.Equal(hash, DESCrypt.Crypt("mypassword", hash));
    }

    [Fact]
    public void Crypt_WrongPasswordDoesNotMatch()
    {
        var hash = DESCrypt.Crypt("correct", "ab");
        Assert.NotEqual(hash, DESCrypt.Crypt("wrong", hash));
    }
}
