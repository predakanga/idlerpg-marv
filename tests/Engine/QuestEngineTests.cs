using Marv.Core.Platform;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Services;
using Marv.Plugins.IdleRpg.Tests.Services;
using NSubstitute;
using Xunit;

namespace Marv.Plugins.IdleRpg.Tests.Engine;

public class QuestEngineTests
{
    private readonly IBot _bot;
    private readonly IdleRpgConfig _config;
    private readonly GameState _state;
    private readonly TestGameClock _testClock;
    private readonly QuestEngine _engine;

    public QuestEngineTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        _config = new IdleRpgConfig
        {
            BotChan = "#test",
            RpBase = 600,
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
        _engine = new QuestEngine(_state, _config, messenger);
    }

    [Fact]
    public async Task TryStartQuest_NotEnoughEligible_DoesNothing()
    {
        for (var i = 0; i < 3; i++)
        {
            _state.Players[$"P{i}"] = new Player
            {
                Name = $"P{i}", Online = true, Level = 50,
                LastLogin = _testClock.Now - 40000,
            };
        }

        await _engine.TryStartQuest(CancellationToken.None);

        Assert.False(_state.Quest.IsActive);
    }

    [Fact]
    public async Task TryStartQuest_LevelTooLow_DoesNothing()
    {
        for (var i = 0; i < 5; i++)
        {
            _state.Players[$"P{i}"] = new Player
            {
                Name = $"P{i}", Online = true, Level = 30,
                LastLogin = _testClock.Now - 40000,
            };
        }

        await _engine.TryStartQuest(CancellationToken.None);

        Assert.False(_state.Quest.IsActive);
    }

    [Fact]
    public async Task CheckTimedQuestCompletion_QuestDone_AwardsQuesters()
    {
        var quest = _state.Quest;
        quest.Questers.AddRange(["P0", "P1", "P2", "P3"]);
        quest.State = QuestState.TimedActive;
        quest.Text = "slay the dragon";
        quest.QTime = _testClock.Now - 1;

        for (var i = 0; i < 4; i++)
        {
            _state.Players[$"P{i}"] = new Player
            {
                Name = $"P{i}", Online = true, Level = 50, Next = 10000
            };
        }

        await _engine.CheckTimedQuestCompletion(CancellationToken.None);

        Assert.False(_state.Quest.IsActive);
        foreach (var i in Enumerable.Range(0, 4))
        {
            Assert.Equal(7500, _state.Players[$"P{i}"].Next);
        }
    }

    [Fact]
    public async Task CheckTimedQuestCompletion_NotYetDone_DoesNothing()
    {
        var quest = _state.Quest;
        quest.Questers.AddRange(["P0", "P1", "P2", "P3"]);
        quest.State = QuestState.TimedActive;
        quest.Text = "slay the dragon";
        quest.QTime = _testClock.Now + 3600;

        for (var i = 0; i < 4; i++)
        {
            _state.Players[$"P{i}"] = new Player
            {
                Name = $"P{i}", Online = true, Level = 50, Next = 10000
            };
        }

        await _engine.CheckTimedQuestCompletion(CancellationToken.None);

        Assert.True(_state.Quest.IsActive);
        Assert.Equal(10000, _state.Players["P0"].Next);
    }

    [Fact]
    public async Task QuestPenCheck_QuesterQuits_PenalizesAll()
    {
        var quest = _state.Quest;
        quest.Questers.AddRange(["P0", "P1", "P2", "P3"]);
        quest.State = QuestState.TimedActive;
        quest.Text = "test";

        for (var i = 0; i < 5; i++)
        {
            _state.Players[$"P{i}"] = new Player
            {
                Name = $"P{i}", Online = true, Level = 0, Next = 1000
            };
        }

        await _engine.QuestPenCheck("P0", CancellationToken.None);

        Assert.False(_state.Quest.IsActive);
        // All online players should have increased TTL from the 15-step penalty
        foreach (var i in Enumerable.Range(0, 5))
        {
            Assert.True(_state.Players[$"P{i}"].Next > 1000);
            Assert.True(_state.Players[$"P{i}"].PenQuest > 0);
        }
    }

    [Fact]
    public async Task QuestPenCheck_NonQuester_DoesNothing()
    {
        var quest = _state.Quest;
        quest.Questers.AddRange(["P0", "P1", "P2", "P3"]);
        quest.State = QuestState.TimedActive;
        quest.Text = "test";

        _state.Players["Other"] = new Player
        {
            Name = "Other", Online = true, Level = 0, Next = 1000
        };

        await _engine.QuestPenCheck("Other", CancellationToken.None);

        Assert.True(_state.Quest.IsActive);
        Assert.Equal(1000, _state.Players["Other"].Next);
    }
}
