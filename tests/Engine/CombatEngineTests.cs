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
        _state = new GameState
        {
            Clock = new TestGameClock(),
            Players = new PlayerRepository(),
            LevelCalc = levelCalc,
            ModLog = new ModifierLog(null),
            PrimNick = "IdleBot",
        };

        var messenger = new ChannelMessenger(_bot, config, _state.ModLog, _state);
        _engine = new CombatEngine(_state, config, messenger);
    }

    [Fact]
    public async Task CollisionFight_ProducesOutput()
    {
        _state.Players.Add(new Player { Name = "A", Nick = "NA", Online = true, Level = 10, Next = 5000 });
        _state.Players.Add(new Player { Name = "B", Nick = "NB", Online = true, Level = 10, Next = 5000 });
        _state.Players["A"]!.Items[ItemSlot.Weapon] = new ItemLevel(50);
        _state.Players["B"]!.Items[ItemSlot.Weapon] = new ItemLevel(50);

        await _engine.CollisionFight("A", "B", CancellationToken.None);

        await _bot.Received().SendMessageAsync("#test",
            Arg.Is<string>(s => s.Contains("has come upon")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CollisionFight_WinnerGainsTtl()
    {
        _state.Players.Add(new Player { Name = "Strong", Nick = "NS", Online = true, Level = 10, Next = 5000 });
        _state.Players.Add(new Player { Name = "Weak", Nick = "NW", Online = true, Level = 10, Next = 5000 });
        _state.Players["Strong"]!.Items[ItemSlot.Weapon] = new ItemLevel(1000);

        await _engine.CollisionFight("Strong", "Weak", CancellationToken.None);

        Assert.NotEqual(5000, _state.Players["Strong"]!.Next);
    }

    [Fact]
    public async Task TeamBattle_NeedsAtLeast6Players()
    {
        for (var i = 0; i < 5; i++)
        {
            _state.Players.Add(new Player
            {
                Name = $"P{i}", Nick = $"N{i}", Online = true, Level = 10, Next = 5000
            });
            _state.Players[$"P{i}"]!.Items[ItemSlot.Weapon] = new ItemLevel(50);
        }

        await _engine.TeamBattle(CancellationToken.None);

        await _bot.DidNotReceive().SendMessageAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task TeamBattle_With6Players_ProducesOutput()
    {
        for (var i = 0; i < 6; i++)
        {
            _state.Players.Add(new Player
            {
                Name = $"P{i}", Nick = $"N{i}", Online = true,
                Level = 10, Next = 5000, X = i * 50, Y = i * 50
            });
            _state.Players[$"P{i}"]!.Items[ItemSlot.Weapon] = new ItemLevel(50);
        }

        await _engine.TeamBattle(CancellationToken.None);

        await _bot.Received().SendMessageAsync("#test",
            Arg.Is<string>(s => s.Contains("team battled")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ChallengeOpp_ProducesOutput()
    {
        _state.Players.Add(new Player
        {
            Name = "Hero", Nick = "NH", Online = true,
            Level = 30, Next = 10000
        });
        _state.Players["Hero"]!.Items[ItemSlot.Weapon] = new ItemLevel(50);

        _state.Players.Add(new Player
        {
            Name = "Villain", Nick = "NV", Online = true,
            Level = 30, Next = 10000
        });
        _state.Players["Villain"]!.Items[ItemSlot.Weapon] = new ItemLevel(50);

        await _engine.ChallengeOpp("Hero", CancellationToken.None);

        await _bot.Received().SendMessageAsync("#test",
            Arg.Is<string>(s => s.Contains("has challenged")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public void ResolveCollisionFight_HigherRoll_Wins()
    {
        var attacker = new Player { Name = "A", Level = 10, Next = 10000 };
        attacker.Items[ItemSlot.Weapon] = new ItemLevel(1000);
        var defender = new Player { Name = "B", Level = 10, Next = 10000 };

        var rng = new Random(42);
        var outcome = CombatEngine.ResolveCollisionFight("A", "B", attacker, defender, "Bot", rng);

        Assert.True(outcome.AttackerWon);
        Assert.Equal("A", outcome.Attacker);
        Assert.Equal("B", outcome.Defender);
        Assert.True(outcome.TimeChange > 0);
    }

    [Fact]
    public void ResolveCollisionFight_TimeChange_CorrectPercentage()
    {
        var attacker = new Player { Name = "A", Level = 40, Next = 10000 };
        attacker.Items[ItemSlot.Weapon] = new ItemLevel(1000);
        var defender = new Player { Name = "B", Level = 40, Next = 10000 };

        var rng = new Random(42);
        var outcome = CombatEngine.ResolveCollisionFight("A", "B", attacker, defender, "Bot", rng);

        Assert.True(outcome.AttackerWon);
        var expectedGain = Math.Max(7, 40 / 4);
        var expectedTime = (long)(expectedGain / 100.0 * 10000);
        Assert.Equal(expectedTime, outcome.TimeChange);
    }

    [Fact]
    public void ApplyCombatOutcome_Win_SubtractsFromAttacker()
    {
        var attacker = new Player { Name = "A", Next = 10000 };
        var outcome = new CombatOutcome("A", "B", true, 100, 50, 200, 100, 700, null, null);

        CombatEngine.ApplyCombatOutcome(outcome, attacker, null);

        Assert.Equal(9300, attacker.Next);
    }

    [Fact]
    public void ApplyCombatOutcome_Loss_AddsToAttacker()
    {
        var attacker = new Player { Name = "A", Next = 10000 };
        var outcome = new CombatOutcome("A", "B", false, 50, 100, 100, 200, 700, null, null);

        CombatEngine.ApplyCombatOutcome(outcome, attacker, null);

        Assert.Equal(10700, attacker.Next);
    }

    [Fact]
    public void ApplyCombatOutcome_CriticalStrike_AddsToDefender()
    {
        var attacker = new Player { Name = "A", Next = 10000 };
        var defender = new Player { Name = "B", Next = 10000 };
        var crit = new CriticalStrike("B", 500);
        var outcome = new CombatOutcome("A", "B", true, 100, 50, 200, 100, 700, crit, null);

        CombatEngine.ApplyCombatOutcome(outcome, attacker, defender);

        Assert.Equal(9300, attacker.Next);
        Assert.Equal(10500, defender.Next);
    }

    [Fact]
    public void ApplyCombatOutcome_ItemSteal_SwapsItems()
    {
        var attacker = new Player { Name = "A", Next = 10000 };
        var defender = new Player { Name = "B", Next = 10000 };
        attacker.Items[ItemSlot.Weapon] = new ItemLevel(10);
        defender.Items[ItemSlot.Weapon] = new ItemLevel(50);

        var steal = new ItemSteal(ItemSlot.Weapon, new ItemLevel(50), new ItemLevel(10));
        var outcome = new CombatOutcome("A", "B", true, 100, 50, 200, 100, 700, null, steal);

        CombatEngine.ApplyCombatOutcome(outcome, attacker, defender);

        Assert.Equal(50, attacker.Items[ItemSlot.Weapon].Level);
        Assert.Equal(10, defender.Items[ItemSlot.Weapon].Level);
    }

    [Fact]
    public void ResolveTeamBattle_FewerThan6_ReturnsNull()
    {
        var online = new List<Player>();
        for (var i = 0; i < 5; i++)
            online.Add(new Player { Name = $"P{i}", Online = true, Level = 10, Next = 5000 });

        var result = CombatEngine.ResolveTeamBattle(online, 500, 500, new Random(42));
        Assert.Null(result);
    }

    [Fact]
    public void ResolveTeamBattle_6Players_ProducesOutcome()
    {
        var online = new List<Player>();
        for (var i = 0; i < 6; i++)
        {
            var p = new Player { Name = $"P{i}", Online = true, Level = 10, Next = 5000, X = i * 50, Y = i * 50 };
            p.Items[ItemSlot.Weapon] = new ItemLevel(50);
            online.Add(p);
        }

        var result = CombatEngine.ResolveTeamBattle(online, 500, 500, new Random(42));

        Assert.NotNull(result);
        var tb = result.Value;
        Assert.Equal(3, tb.Team1.Count);
        Assert.Equal(3, tb.Team2.Count);
        Assert.True(tb.TimeChange > 0);
    }
}
