using Marv.Core.Platform;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Services;
using Marv.Plugins.IdleRpg.Tests.Services;
using NSubstitute;
using Xunit;

namespace Marv.Plugins.IdleRpg.Tests.Engine;

public class CombatEngineTests
{
    private readonly IBot _bot;
    private readonly GameState _state;
    private readonly CombatEngine _engine;

    public CombatEngineTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var config = new IdleRpgConfig { BotChan = "#test" };
        var levelCalc = new LevelCalculator(config.RpBase, config.RpStep, config.RpPenStep);
        var penaltyEngine = new PenaltyEngine(levelCalc, config.RpBase, config.LimitPen);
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

        var messenger = new ChannelMessenger(_bot, config, _state.ModLog, _state);
        _engine = new CombatEngine(_state, config, messenger);
    }

    [Fact]
    public async Task CollisionFight_ProducesOutput()
    {
        _state.Players["A"] = new Player { Name = "A", Nick = "NA", Online = true, Level = 10, Next = 5000 };
        _state.Players["B"] = new Player { Name = "B", Nick = "NB", Online = true, Level = 10, Next = 5000 };
        _state.Players["A"].Items[ItemSlot.Weapon] = new ItemLevel(50);
        _state.Players["B"].Items[ItemSlot.Weapon] = new ItemLevel(50);

        await _engine.CollisionFight("A", "B", CancellationToken.None);

        await _bot.Received().SendMessageAsync("#test",
            Arg.Is<string>(s => s.Contains("has come upon")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CollisionFight_WinnerGainsTtl()
    {
        _state.Players["Strong"] = new Player { Name = "Strong", Nick = "NS", Online = true, Level = 10, Next = 5000 };
        _state.Players["Weak"] = new Player { Name = "Weak", Nick = "NW", Online = true, Level = 10, Next = 5000 };
        _state.Players["Strong"].Items[ItemSlot.Weapon] = new ItemLevel(1000);

        await _engine.CollisionFight("Strong", "Weak", CancellationToken.None);

        // Strong should almost certainly win; TTL should change
        Assert.NotEqual(5000, _state.Players["Strong"].Next);
    }

    [Fact]
    public async Task TeamBattle_NeedsAtLeast6Players()
    {
        for (var i = 0; i < 5; i++)
        {
            _state.Players[$"P{i}"] = new Player
            {
                Name = $"P{i}", Nick = $"N{i}", Online = true, Level = 10, Next = 5000
            };
            _state.Players[$"P{i}"].Items[ItemSlot.Weapon] = new ItemLevel(50);
        }

        await _engine.TeamBattle(CancellationToken.None);

        // Less than 6 players, no battle should occur
        await _bot.DidNotReceive().SendMessageAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task TeamBattle_With6Players_ProducesOutput()
    {
        for (var i = 0; i < 6; i++)
        {
            _state.Players[$"P{i}"] = new Player
            {
                Name = $"P{i}", Nick = $"N{i}", Online = true,
                Level = 10, Next = 5000, X = i * 50, Y = i * 50
            };
            _state.Players[$"P{i}"].Items[ItemSlot.Weapon] = new ItemLevel(50);
        }

        await _engine.TeamBattle(CancellationToken.None);

        await _bot.Received().SendMessageAsync("#test",
            Arg.Is<string>(s => s.Contains("team battled")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ChallengeOpp_ProducesOutput()
    {
        _state.Players["Hero"] = new Player
        {
            Name = "Hero", Nick = "NH", Online = true,
            Level = 30, Next = 10000
        };
        _state.Players["Hero"].Items[ItemSlot.Weapon] = new ItemLevel(50);

        _state.Players["Villain"] = new Player
        {
            Name = "Villain", Nick = "NV", Online = true,
            Level = 30, Next = 10000
        };
        _state.Players["Villain"].Items[ItemSlot.Weapon] = new ItemLevel(50);

        await _engine.ChallengeOpp("Hero", CancellationToken.None);

        await _bot.Received().SendMessageAsync("#test",
            Arg.Is<string>(s => s.Contains("has challenged")),
            Arg.Any<CancellationToken>());
    }
}
