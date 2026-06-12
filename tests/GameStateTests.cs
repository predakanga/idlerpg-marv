using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Services;
using Marv.Plugins.IdleRpg.Tests.Services;
using Xunit;

namespace Marv.Plugins.IdleRpg.Tests;

public class GameStateTests
{
    private readonly GameState _state;

    public GameStateTests()
    {
        var levelCalc = new LevelCalculator(600, 1.16, 1.14);

        _state = new GameState
        {
            Clock = new TestGameClock(),
            Players = new PlayerRepository(),
            LevelCalc = levelCalc,
            ModLog = new ModifierLog(null),
            PrimNick = "IdleBot",
        };
    }

    [Fact]
    public void Clock_ReturnsReasonableTimestamp()
    {
        var now = _state.Clock.Now;
        Assert.True(now > 1700000000);
        Assert.True(now < 2000000000);
    }
}
