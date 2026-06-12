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
    private readonly PlayerRepository _repo;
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
        _testClock = new TestGameClock();
        var rng = new Random(42);
        _repo = new PlayerRepository();

        var messenger = new ChannelMessenger(_bot, _config, new ModifierLog(null));
        _engine = new QuestEngine(_repo, _testClock, levelCalc, rng, _config, messenger, []);
    }

    [Fact]
    public async Task TryStartQuest_NotEnoughEligible_DoesNothing()
    {
        for (var i = 0; i < 3; i++)
        {
            _repo.Add(new Player
            {
                Name = $"P{i}", Online = true, Level = 50,
                LastLogin = _testClock.Now - 40000,
            });
        }

        await _engine.TryStartQuest(CancellationToken.None);

        Assert.False(_engine.Quest.IsActive);
    }

    [Fact]
    public async Task TryStartQuest_LevelTooLow_DoesNothing()
    {
        for (var i = 0; i < 5; i++)
        {
            _repo.Add(new Player
            {
                Name = $"P{i}", Online = true, Level = 30,
                LastLogin = _testClock.Now - 40000,
            });
        }

        await _engine.TryStartQuest(CancellationToken.None);

        Assert.False(_engine.Quest.IsActive);
    }

    [Fact]
    public async Task CheckTimedQuestCompletion_QuestDone_AwardsQuesters()
    {
        var quest = _engine.Quest;
        quest.Questers.AddRange(["P0", "P1", "P2", "P3"]);
        quest.State = QuestState.TimedActive;
        quest.Text = "slay the dragon";
        quest.QTime = _testClock.Now - 1;

        for (var i = 0; i < 4; i++)
        {
            _repo.Add(new Player
            {
                Name = $"P{i}", Online = true, Level = 50, Next = 10000
            });
        }

        await _engine.CheckTimedQuestCompletion(CancellationToken.None);

        Assert.False(_engine.Quest.IsActive);
        foreach (var i in Enumerable.Range(0, 4))
        {
            Assert.Equal(7500, _repo[$"P{i}"]!.Next);
        }
    }

    [Fact]
    public async Task CheckTimedQuestCompletion_NotYetDone_DoesNothing()
    {
        var quest = _engine.Quest;
        quest.Questers.AddRange(["P0", "P1", "P2", "P3"]);
        quest.State = QuestState.TimedActive;
        quest.Text = "slay the dragon";
        quest.QTime = _testClock.Now + 3600;

        for (var i = 0; i < 4; i++)
        {
            _repo.Add(new Player
            {
                Name = $"P{i}", Online = true, Level = 50, Next = 10000
            });
        }

        await _engine.CheckTimedQuestCompletion(CancellationToken.None);

        Assert.True(_engine.Quest.IsActive);
        Assert.Equal(10000, _repo["P0"]!.Next);
    }

    [Fact]
    public async Task QuestPenCheck_QuesterQuits_PenalizesAll()
    {
        var quest = _engine.Quest;
        quest.Questers.AddRange(["P0", "P1", "P2", "P3"]);
        quest.State = QuestState.TimedActive;
        quest.Text = "test";

        for (var i = 0; i < 5; i++)
        {
            _repo.Add(new Player
            {
                Name = $"P{i}", Online = true, Level = 0, Next = 1000
            });
        }

        await _engine.QuestPenCheck("P0", CancellationToken.None);

        Assert.False(_engine.Quest.IsActive);
        // All online players should have increased TTL from the 15-step penalty
        foreach (var i in Enumerable.Range(0, 5))
        {
            Assert.True(_repo[$"P{i}"]!.Next > 1000);
            Assert.True(_repo[$"P{i}"]!.PenQuest > 0);
        }
    }

    [Fact]
    public async Task QuestPenCheck_NonQuester_DoesNothing()
    {
        var quest = _engine.Quest;
        quest.Questers.AddRange(["P0", "P1", "P2", "P3"]);
        quest.State = QuestState.TimedActive;
        quest.Text = "test";

        _repo.Add(new Player
        {
            Name = "Other", Online = true, Level = 0, Next = 1000
        });

        await _engine.QuestPenCheck("Other", CancellationToken.None);

        Assert.True(_engine.Quest.IsActive);
        Assert.Equal(1000, _repo["Other"]!.Next);
    }
}
