using Marv.Plugins.IdleRpg.Engine;
using Xunit;

namespace Marv.Plugins.IdleRpg.Tests.Engine;

public class PenaltyCalculatorTests
{
    private readonly LevelCalculator _levelCalc = new(600, 1.16, 1.14);

    [Fact]
    public void CalculatePenalty_Quit_Level0()
    {
        var calc = new PenaltyCalculator(_levelCalc, 600, 0);
        Assert.Equal(20, calc.CalculatePenalty(PenaltyType.Quit, 0));
    }

    [Fact]
    public void CalculatePenalty_Nick_Level0()
    {
        var calc = new PenaltyCalculator(_levelCalc, 600, 0);
        Assert.Equal(30, calc.CalculatePenalty(PenaltyType.Nick, 0));
    }

    [Fact]
    public void CalculatePenalty_Part_Level0()
    {
        var calc = new PenaltyCalculator(_levelCalc, 600, 0);
        Assert.Equal(200, calc.CalculatePenalty(PenaltyType.Part, 0));
    }

    [Fact]
    public void CalculatePenalty_Kick_Level0()
    {
        var calc = new PenaltyCalculator(_levelCalc, 600, 0);
        Assert.Equal(250, calc.CalculatePenalty(PenaltyType.Kick, 0));
    }

    [Fact]
    public void CalculatePenalty_Message_Level0()
    {
        var calc = new PenaltyCalculator(_levelCalc, 600, 0);
        Assert.Equal(10, calc.CalculatePenalty(PenaltyType.Message, 0, 10));
    }

    [Fact]
    public void CalculatePenalty_LimitPen_Caps()
    {
        var calc = new PenaltyCalculator(_levelCalc, 600, 100);
        Assert.Equal(100, calc.CalculatePenalty(PenaltyType.Part, 0));
    }
}
