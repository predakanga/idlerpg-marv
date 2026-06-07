using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Models;
using Xunit;

namespace Marv.Plugins.IdleRpg.Tests.Engine;

public class PenaltyEngineTests
{
    private readonly LevelCalculator _levelCalc = new(600, 1.16, 1.14);

    [Fact]
    public void CalculatePenalty_Quit_Level0()
    {
        var engine = new PenaltyEngine(_levelCalc, 600, 0);
        // 20 * 600 / 600 = 20
        Assert.Equal(20, engine.CalculatePenalty(PenaltyType.Quit, 0));
    }

    [Fact]
    public void CalculatePenalty_Nick_Level0()
    {
        var engine = new PenaltyEngine(_levelCalc, 600, 0);
        // 30 * 600 / 600 = 30
        Assert.Equal(30, engine.CalculatePenalty(PenaltyType.Nick, 0));
    }

    [Fact]
    public void CalculatePenalty_Part_Level0()
    {
        var engine = new PenaltyEngine(_levelCalc, 600, 0);
        // 200 * 600 / 600 = 200
        Assert.Equal(200, engine.CalculatePenalty(PenaltyType.Part, 0));
    }

    [Fact]
    public void CalculatePenalty_Kick_Level0()
    {
        var engine = new PenaltyEngine(_levelCalc, 600, 0);
        // 250 * 600 / 600 = 250
        Assert.Equal(250, engine.CalculatePenalty(PenaltyType.Kick, 0));
    }

    [Fact]
    public void CalculatePenalty_Message_Level0()
    {
        var engine = new PenaltyEngine(_levelCalc, 600, 0);
        // 10 * 600 / 600 = 10
        Assert.Equal(10, engine.CalculatePenalty(PenaltyType.Message, 0, 10));
    }

    [Fact]
    public void CalculatePenalty_LimitPen_Caps()
    {
        var engine = new PenaltyEngine(_levelCalc, 600, 100);
        // Part at level 0 = 200, but capped at 100
        Assert.Equal(100, engine.CalculatePenalty(PenaltyType.Part, 0));
    }

    [Fact]
    public void ApplyPenalty_Quit_SetsOfflineAndIncreasesNext()
    {
        var engine = new PenaltyEngine(_levelCalc, 600, 0);
        var player = new Player { Name = "test", Online = true, Next = 1000 };

        var pen = engine.ApplyPenalty(player, PenaltyType.Quit);

        Assert.Equal(20, pen);
        Assert.False(player.Online);
        Assert.Equal(1020, player.Next);
        Assert.Equal(20, player.PenQuit);
    }

    [Fact]
    public void ApplyPenalty_Nick_StaysOnline()
    {
        var engine = new PenaltyEngine(_levelCalc, 600, 0);
        var player = new Player { Name = "test", Online = true, Next = 500 };

        engine.ApplyPenalty(player, PenaltyType.Nick);

        Assert.True(player.Online);
        Assert.Equal(530, player.Next);
        Assert.Equal(30, player.PenNick);
    }

    [Fact]
    public void ApplyPenalty_Part_SetsOffline()
    {
        var engine = new PenaltyEngine(_levelCalc, 600, 0);
        var player = new Player { Name = "test", Online = true, Next = 500 };

        engine.ApplyPenalty(player, PenaltyType.Part);

        Assert.False(player.Online);
    }
}
