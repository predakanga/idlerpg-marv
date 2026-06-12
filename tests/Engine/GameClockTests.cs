using Marv.Core.Platform;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Services;
using Marv.Plugins.IdleRpg.Tests.Services;
using NSubstitute;
using Xunit;

namespace Marv.Plugins.IdleRpg.Tests.Engine;

public class GameClockTests
{
    private readonly IBot _bot;
    private readonly IdleRpgConfig _config;
    private readonly PlayerRepository _repo;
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
        var levelCalc = TestFactory.LevelCalc(_config);
        var penaltyCalc = TestFactory.PenaltyCalc(levelCalc, _config);
        _testClock = new TestGameClock();
        var rng = new Random(42);
        var mapItems = TestFactory.MapItems(_testClock);
        _repo = TestFactory.EmptyRepo();

        var messenger = new ChannelMessenger(_bot, _config, TestFactory.ModLog());
        _channelTracker = new ChannelTracker();
        var netsplitTracker = new NetsplitTracker();
        var eventEngine = new EventEngine(_repo, _testClock, rng, mapItems, _config, messenger, TestFactory.EmptyTexts());
        var combatEngine = new CombatEngine(_repo, _bot, rng, TestFactory.MarvOpts(), _config, messenger);
        var movementEngine = new MovementEngine(_repo, _testClock, rng, mapItems, _config, combatEngine, eventEngine, messenger);
        var questEngine = new QuestEngine(_repo, _testClock, levelCalc, rng, _config, messenger, TestFactory.EmptyTexts());

        _clock = new GameClock(_repo, _testClock, levelCalc, rng, mapItems, _config, _bot, TestFactory.MarvOpts(), messenger, _channelTracker, new InMemoryPlayerStore(), eventEngine, combatEngine, movementEngine, questEngine, netsplitTracker, penaltyCalc);
    }

    [Fact]
    public async Task Tick_NoOnlinePlayers_DoesNothing()
    {
        _repo.Add(new Player
        {
            Name = "Hero", Nick = "HN", Online = false, Level = 5, Next = 5000,
        });

        await _clock.Tick(CancellationToken.None);

        Assert.Equal(5000, _repo["Hero"]!.Next);
    }

    [Fact]
    public async Task Tick_ReducesPlayerTtl()
    {
        _clock.InitializeTickTime();
        _testClock.Now += 10;

        _repo.Add(new Player
        {
            Name = "Hero", Nick = "HN", Online = true, Level = 5, Next = 50000,
        });
        _channelTracker.TrackJoin("HN", _testClock.Now - 100);

        await _clock.Tick(CancellationToken.None);

        Assert.True(_repo["Hero"]!.Next < 50000);
    }

    [Fact]
    public async Task Tick_PlayerLevelsUp_WhenNextReachesZero()
    {
        _clock.InitializeTickTime();
        _testClock.Now += 10;

        _repo.Add(new Player
        {
            Name = "Hero", Nick = "HN", Online = true, Level = 5, Next = 5,
            Class = "Warrior",
        });
        _channelTracker.TrackJoin("HN", _testClock.Now - 100);

        await _clock.Tick(CancellationToken.None);

        Assert.Equal(6, _repo["Hero"]!.Level);
        await _bot.Received().SendMessageAsync("#test",
            Arg.Is<string>(s => s.Contains("attained level 6")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Tick_LastTimeOne_SkipsLevelProcessing()
    {
        _repo.Add(new Player
        {
            Name = "Hero", Nick = "HN", Online = true, Level = 5, Next = 5,
        });
        _channelTracker.TrackJoin("HN", _testClock.Now - 100);

        await _clock.Tick(CancellationToken.None);

        Assert.Equal(5, _repo["Hero"]!.Next);
        Assert.Equal(5, _repo["Hero"]!.Level);
    }
}
