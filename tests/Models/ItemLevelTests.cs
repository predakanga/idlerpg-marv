using Marv.Plugins.IdleRpg.Models;
using Xunit;

namespace Marv.Plugins.IdleRpg.Tests.Models;

public class ItemLevelTests
{
    [Theory]
    [InlineData("0", 0, null)]
    [InlineData("75", 75, null)]
    [InlineData("150d", 150, 'd')]
    [InlineData("300g", 300, 'g')]
    [InlineData("50a", 50, 'a')]
    public void Parse_ValidStrings(string input, int expectedLevel, char? expectedTag)
    {
        var result = ItemLevel.Parse(input);
        Assert.Equal(expectedLevel, result.Level);
        Assert.Equal(expectedTag, result.Tag);
    }

    [Theory]
    [InlineData("0", "0")]
    [InlineData("75", "75")]
    [InlineData("150d", "150d")]
    public void ToString_RoundTrips(string input, string expected)
    {
        var result = ItemLevel.Parse(input);
        Assert.Equal(expected, result.ToString());
    }

    [Fact]
    public void Comparison_ByLevel()
    {
        var low = new ItemLevel(10);
        var high = new ItemLevel(50, 'a');
        Assert.True(high > low);
        Assert.True(low < high);
        Assert.False(low > high);
    }

    [Fact]
    public void Parse_EmptyString_ReturnsFalse()
    {
        Assert.False(ItemLevel.TryParse("", out _));
    }

    [Fact]
    public void Parse_InvalidString_Throws()
    {
        Assert.Throws<FormatException>(() => ItemLevel.Parse("abc"));
    }
}
