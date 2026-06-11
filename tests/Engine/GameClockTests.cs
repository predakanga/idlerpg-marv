using Marv.Core.Platform;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Persistence;
using Marv.Plugins.IdleRpg.Services;
using Marv.Plugins.IdleRpg.Tests.Services;
using NSubstitute;
using Xunit;

namespace Marv.Plugins.IdleRpg.Tests.Engine;

public class GameClockTests
{
    private readonly IBot _bot;
    private readonly IdleRpgConfig _config;
    private readonly GameState _state;
    private readonly TestGameClock _testClock;
    private readonly ChannelTracker _channelTracker;
    private readonly GameClock _clock;

    public GameClockTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        _config = new IdleRpgConfig
        {
            BotChan = "#test",
            RpBase = 600,
            SelfClock = 3,
            WriteQuestFile = false,
        };
        var levelCalc = new LevelCalculator(_config.RpBase, _config.RpStep, _config.RpPenStep);
        var penaltyEngine = new PenaltyEngine(levelCalc, _config.RpBase, _config.LimitPen);
        var itemEngine = new ItemEngine("IdleBot");

        _testClock = new TestGameClock();
        _state = new GameState
        {
            Clock = _testClock,
            LevelCalc = levelCalc,
            PenaltyEngine = penaltyEngine,
            ItemEngine = itemEngine,
            ModLog = new ModifierLog(null),
            PrimNick = "IdleBot",
        };

        var messenger = new ChannelMessenger(_bot, _config, _state.ModLog, _state);
        _channelTracker = new ChannelTracker();
        var eventEngine = new EventEngine(_state, _config, messenger);
        var combatEngine = new CombatEngine(_state, _config, messenger);
        var movementEngine = new MovementEngine(_state, _config, combatEngine, eventEngine, messenger);
        var questEngine = new QuestEngine(_state, _config, messenger);

        _clock = new GameClock(_state, _config, _bot, messenger, _channelTracker, Substitute.For<IPlayerStore>(), eventEngine, combatEngine, movementEngine, questEngine);
    }

    [Fact]
    public async Task Tick_NoOnlinePlayers_DoesNothing()
    {
        _state.Players["Hero"] = new Player
        {
            Name = "Hero", Nick = "HN", Online = false, Level = 5, Next = 5000,
        };

        await _clock.Tick(CancellationToken.None);

        Assert.Equal(5000, _state.Players["Hero"].Next);
    }

    [Fact]
    public async Task Tick_ResetsLastReg()
    {
        _state.LastReg = 5;

        await _clock.Tick(CancellationToken.None);

        Assert.Equal(0, _state.LastReg);
    }

    [Fact]
    public async Task Tick_ReducesPlayerTtl()
    {
        _state.LastTime = _testClock.Now - 10;
        _state.Players["Hero"] = new Player
        {
            Name = "Hero", Nick = "HN", Online = true, Level = 5, Next = 50000,
        };
        _channelTracker.TrackJoin("HN", _testClock.Now - 100);

        await _clock.Tick(CancellationToken.None);

        Assert.True(_state.Players["Hero"].Next < 50000);
    }

    [Fact]
    public async Task Tick_PlayerLevelsUp_WhenNextReachesZero()
    {
        _state.LastTime = _testClock.Now - 10;
        _state.Players["Hero"] = new Player
        {
            Name = "Hero", Nick = "HN", Online = true, Level = 5, Next = 5,
            Class = "Warrior",
        };
        _channelTracker.TrackJoin("HN", _testClock.Now - 100);

        await _clock.Tick(CancellationToken.None);

        Assert.Equal(6, _state.Players["Hero"].Level);
        await _bot.Received().SendMessageAsync("#test",
            Arg.Is<string>(s => s.Contains("attained level 6")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Tick_LastTimeOne_SkipsLevelProcessing()
    {
        _state.LastTime = 1;
        _state.Players["Hero"] = new Player
        {
            Name = "Hero", Nick = "HN", Online = true, Level = 5, Next = 5,
        };
        _channelTracker.TrackJoin("HN", _testClock.Now - 100);

        await _clock.Tick(CancellationToken.None);

        Assert.Equal(5, _state.Players["Hero"].Next);
        Assert.Equal(5, _state.Players["Hero"].Level);
    }
}
