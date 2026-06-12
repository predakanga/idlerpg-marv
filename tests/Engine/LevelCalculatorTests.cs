using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Tests.Services;
using Xunit;

namespace Marv.Plugins.IdleRpg.Tests.Engine;

public class LevelCalculatorTests
{
    private readonly LevelCalculator _calc = new(TestFactory.Opts(new IdleRpgConfig { RpBase = 600, RpStep = 1.16, RpPenStep = 1.14 }));

    [Fact]
    public void Ttl_Level0_ReturnsBase()
    {
        Assert.Equal(600, _calc.Ttl(0));
    }

    [Fact]
    public void Ttl_Level1_ReturnsBaseTimesStep()
    {
        // 600 * 1.16 = 696
        Assert.Equal(696, _calc.Ttl(1));
    }

    [Fact]
    public void Ttl_Level60_UsesExponential()
    {
        var expected = (long)(600 * Math.Pow(1.16, 60));
        Assert.Equal(expected, _calc.Ttl(60));
    }

    [Fact]
    public void Ttl_Level61_AddsLinear()
    {
        var base60 = (long)(600 * Math.Pow(1.16, 60));
        Assert.Equal(base60 + 86400, _calc.Ttl(61));
    }

    [Fact]
    public void Ttl_Level65_AddsLinear()
    {
        var base60 = (long)(600 * Math.Pow(1.16, 60));
        Assert.Equal(base60 + 86400 * 5, _calc.Ttl(65));
    }

    [Fact]
    public void PenaltyTtl_Level0_ReturnsBase()
    {
        Assert.Equal(600, _calc.PenaltyTtl(0));
    }

    [Fact]
    public void PenaltyTtl_Level1_UsesPenStep()
    {
        // 600 * 1.14 = 683 (truncated from 683.999...)
        Assert.Equal((long)(600 * Math.Pow(1.14, 1)), _calc.PenaltyTtl(1));
    }

    [Fact]
    public void PenaltyTtl_Level61_AddsLinear()
    {
        var base60 = (long)(600 * Math.Pow(1.14, 60));
        Assert.Equal(base60 + 86400, _calc.PenaltyTtl(61));
    }
}
