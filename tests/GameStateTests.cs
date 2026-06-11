using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Tests.Services;
using Xunit;

namespace Marv.Plugins.IdleRpg.Tests;

public class GameStateTests
{
    private readonly GameState _state;

    public GameStateTests()
    {
        var levelCalc = new LevelCalculator(600, 1.16, 1.14);
        var penaltyEngine = new PenaltyEngine(levelCalc, 600, 604800);
        var itemEngine = new ItemEngine("IdleBot");

        _state = new GameState
        {
            Clock = new TestGameClock(),
            LevelCalc = levelCalc,
            PenaltyEngine = penaltyEngine,
            ItemEngine = itemEngine,
            ModLog = new ModifierLog(null),
            PrimNick = "IdleBot",
        };
    }

    [Fact]
    public void FindUser_ReturnsName_WhenOnline()
    {
        _state.Players["Hero"] = new Player
        {
            Name = "Hero", Nick = "HeroNick", Online = true,
        };

        Assert.Equal("Hero", _state.FindUser("HeroNick"));
    }

    [Fact]
    public void FindUser_ReturnsNull_WhenOffline()
    {
        _state.Players["Hero"] = new Player
        {
            Name = "Hero", Nick = "HeroNick", Online = false,
        };

        Assert.Null(_state.FindUser("HeroNick"));
    }

    [Fact]
    public void FindUser_IsCaseInsensitive()
    {
        _state.Players["Hero"] = new Player
        {
            Name = "Hero", Nick = "HeroNick", Online = true,
        };

        Assert.Equal("Hero", _state.FindUser("heronick"));
    }

    [Fact]
    public void FindUser_ReturnsNull_ForUnknownNick()
    {
        Assert.Null(_state.FindUser("Nobody"));
    }

    [Fact]
    public void HasAccess_True_ForAdmin()
    {
        _state.Players["Admin"] = new Player
        {
            Name = "Admin", IsAdmin = true,
        };

        Assert.True(_state.HasAccess("Admin"));
    }

    [Fact]
    public void HasAccess_False_ForNonAdmin()
    {
        _state.Players["Normal"] = new Player
        {
            Name = "Normal", IsAdmin = false,
        };

        Assert.False(_state.HasAccess("Normal"));
    }

    [Fact]
    public void HasAccess_False_ForNull()
    {
        Assert.False(_state.HasAccess(null));
    }

    [Fact]
    public void HasAccess_False_ForMissing()
    {
        Assert.False(_state.HasAccess("NonExistent"));
    }

    [Fact]
    public void OnChan_IsCaseInsensitive()
    {
        _state.OnChan["TestNick"] = 123;

        Assert.True(_state.OnChan.ContainsKey("testnick"));
        Assert.True(_state.OnChan.ContainsKey("TESTNICK"));
    }

    [Fact]
    public void Clock_ReturnsReasonableTimestamp()
    {
        var now = _state.Clock.Now;
        Assert.True(now > 1700000000);
        Assert.True(now < 2000000000);
    }

    [Fact]
    public void SnapshotOnlinePlayers_BuildsPrevOnlineAndClearsOnline()
    {
        _state.Players["Hero"] = new Player
        {
            Name = "Hero", Nick = "HeroNick", Online = true,
            UserHost = "HeroNick!user@hero.host",
        };
        _state.Players["Offline"] = new Player
        {
            Name = "Offline", Nick = "", Online = false,
            UserHost = "old!user@old.host",
        };
        _state.OnChan["HeroNick"] = 123;

        _state.SnapshotOnlinePlayers();

        Assert.Single(_state.PrevOnline);
        Assert.Equal("Hero", _state.PrevOnline["user@hero.host"]);
        Assert.False(_state.Players["Hero"].Online);
        Assert.Equal("", _state.Players["Hero"].Nick);
        Assert.Empty(_state.OnChan);
    }
}
