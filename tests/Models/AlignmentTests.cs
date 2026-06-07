using Marv.Plugins.IdleRpg.Models;
using Xunit;

namespace Marv.Plugins.IdleRpg.Tests.Models;

public class AlignmentTests
{
    [Theory]
    [InlineData(Alignment.Neutral, "n")]
    [InlineData(Alignment.Good, "g")]
    [InlineData(Alignment.Evil, "e")]
    public void ToCode_MatchesOriginal(Alignment alignment, string expected)
    {
        Assert.Equal(expected, alignment.ToCode());
    }

    [Theory]
    [InlineData("g", Alignment.Good)]
    [InlineData("good", Alignment.Good)]
    [InlineData("e", Alignment.Evil)]
    [InlineData("evil", Alignment.Evil)]
    [InlineData("n", Alignment.Neutral)]
    [InlineData("neutral", Alignment.Neutral)]
    [InlineData("x", Alignment.Neutral)]
    public void ParseAlignment_HandlesAllInputs(string input, Alignment expected)
    {
        Assert.Equal(expected, AlignmentExtensions.ParseAlignment(input));
    }
}
