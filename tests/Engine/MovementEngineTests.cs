using Marv.Core.Platform;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Services;
using Marv.Plugins.IdleRpg.Tests.Services;
using NSubstitute;
using Xunit;

namespace Marv.Plugins.IdleRpg.Tests.Engine;

public class MovementEngineTests
{
    private readonly IBot _bot;
    private readonly IdleRpgConfig _config;
    private readonly PlayerRepository _repo;
    private readonly MovementEngine _engine;
    private readonly Quest _quest;

    public MovementEngineTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        _config = new IdleRpgConfig { BotChan = "#test", MapX = 500, MapY = 500, SelfClock = 1 };
        var clock = new TestGameClock();
        var rng = new Random(42);
        var mapItems = new MapItemManager();
        _repo = new PlayerRepository();

        var messenger = new ChannelMessenger(_bot, _config, new ModifierLog(null));
        var combat = new CombatEngine(_repo, _bot, rng, "IdleBot", _config, messenger);
        var events = new EventEngine(_repo, clock, rng, mapItems, _config, messenger, [], []);
        _engine = new MovementEngine(_repo, clock, rng, mapItems, _config, combat, events, messenger);
        _quest = new Quest();
    }

    [Fact]
    public async Task MovePlayers_MovesOnlinePlayers()
    {
        _repo.Add(new Player
        {
            Name = "Hero", Nick = "NH", Online = true,
            Level = 5, Next = 5000, X = 250, Y = 250
        });

        var origX = _repo["Hero"]!.X;
        var origY = _repo["Hero"]!.Y;

        // Run enough times that at least one move happens
        for (var i = 0; i < 100; i++)
            await _engine.MovePlayers(_quest, CancellationToken.None);

        var moved = _repo["Hero"]!.X != origX || _repo["Hero"]!.Y != origY;
        Assert.True(moved);
    }

    [Fact]
    public async Task MovePlayers_DoesNotMoveOfflinePlayers()
    {
        _repo.Add(new Player
        {
            Name = "Offline", Nick = "NO", Online = false,
            X = 100, Y = 100
        });

        await _engine.MovePlayers(_quest, CancellationToken.None);

        Assert.Equal(100, _repo["Offline"]!.X);
        Assert.Equal(100, _repo["Offline"]!.Y);
    }

    [Fact]
    public async Task MovePlayers_WrapsAroundMapEdges()
    {
        _repo.Add(new Player
        {
            Name = "Edge", Nick = "NE", Online = true,
            X = _config.MapX, Y = _config.MapY
        });

        // Run many times to hit edge wrapping
        for (var i = 0; i < 1000; i++)
            await _engine.MovePlayers(_quest, CancellationToken.None);

        // Player should still be within map bounds
        Assert.InRange(_repo["Edge"]!.X, 0, _config.MapX);
        Assert.InRange(_repo["Edge"]!.Y, 0, _config.MapY);
    }

    [Fact]
    public void Step_MovesAtMostOneInEachAxis()
    {
        var rng = new Random(42);
        for (var i = 0; i < 1000; i++)
        {
            var (nx, ny) = MovementEngine.Step(250, 250, 500, 500, rng);
            Assert.InRange(nx, 249, 251);
            Assert.InRange(ny, 249, 251);
        }
    }

    [Fact]
    public void Step_WrapsXOverMax()
    {
        var rng = new Random();
        bool wrapped = false;
        for (var i = 0; i < 1000; i++)
        {
            var (nx, _) = MovementEngine.Step(500, 250, 500, 500, rng);
            if (nx == 0) { wrapped = true; break; }
        }
        Assert.True(wrapped);
    }

    [Fact]
    public void Step_WrapsXUnderZero()
    {
        var rng = new Random();
        bool wrapped = false;
        for (var i = 0; i < 1000; i++)
        {
            var (nx, _) = MovementEngine.Step(0, 250, 500, 500, rng);
            if (nx == 500) { wrapped = true; break; }
        }
        Assert.True(wrapped);
    }

    [Fact]
    public void Step_WrapsYOverMax()
    {
        var rng = new Random();
        bool wrapped = false;
        for (var i = 0; i < 1000; i++)
        {
            var (_, ny) = MovementEngine.Step(250, 500, 500, 500, rng);
            if (ny == 0) { wrapped = true; break; }
        }
        Assert.True(wrapped);
    }

    [Fact]
    public void Step_WrapsYUnderZero()
    {
        var rng = new Random();
        bool wrapped = false;
        for (var i = 0; i < 1000; i++)
        {
            var (_, ny) = MovementEngine.Step(250, 0, 500, 500, rng);
            if (ny == 500) { wrapped = true; break; }
        }
        Assert.True(wrapped);
    }
}
