using Marv.Core.Platform;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Services;
using Marv.Plugins.IdleRpg.Tests.Services;
using NSubstitute;
using Xunit;

namespace Marv.Plugins.IdleRpg.Tests.Engine;

public class EventEngineTests
{
    private readonly IBot _bot;
    private readonly PlayerRepository _repo;
    private readonly MapItemManager _mapItems;
    private readonly EventEngine _engine;

    public EventEngineTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var config = new IdleRpgConfig { BotChan = "#test" };
        var clock = new TestGameClock();
        _repo = TestFactory.EmptyRepo();
        _mapItems = TestFactory.MapItems(clock);

        var messenger = new ChannelMessenger(_bot, config, TestFactory.ModLog());
        _engine = new EventEngine(_repo, clock, new Random(42), _mapItems, config, messenger, TestFactory.EmptyTexts());
    }

    [Fact]
    public async Task Hog_ModifiesPlayerTtl()
    {
        _repo.Add(new Player
        {
            Name = "Hero", Nick = "HeroNick", Online = true,
            Level = 10, Next = 10000
        });

        var originalNext = _repo["Hero"]!.Next;
        await _engine.HandOfGod(CancellationToken.None);

        Assert.NotEqual(originalNext, _repo["Hero"]!.Next);
        await _bot.Received().SendMessageAsync("#test", Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Hog_NoOnlinePlayers_DoesNothing()
    {
        _repo.Add(new Player { Name = "Offline", Online = false });
        await _engine.HandOfGod(CancellationToken.None);
        await _bot.DidNotReceive().SendMessageAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Goodness_TwoGoodPlayers_ReducesTtl()
    {
        _repo.Add(new Player
        {
            Name = "Good1", Nick = "G1", Online = true,
            Alignment = Alignment.Good, Next = 10000
        });
        _repo.Add(new Player
        {
            Name = "Good2", Nick = "G2", Online = true,
            Alignment = Alignment.Good, Next = 8000
        });

        await _engine.Goodness(CancellationToken.None);

        Assert.True(_repo["Good1"]!.Next < 10000);
        Assert.True(_repo["Good2"]!.Next < 8000);
    }

    [Fact]
    public async Task Goodness_OnlyOneGoodPlayer_DoesNothing()
    {
        _repo.Add(new Player
        {
            Name = "Good1", Nick = "G1", Online = true,
            Alignment = Alignment.Good, Next = 10000
        });

        await _engine.Goodness(CancellationToken.None);

        Assert.Equal(10000, _repo["Good1"]!.Next);
    }

    [Fact]
    public async Task Evilness_Punishment_IncreaseTtl()
    {
        _repo.Add(new Player
        {
            Name = "Evil1", Nick = "E1", Online = true,
            Alignment = Alignment.Evil, Next = 10000
        });

        for (var i = 0; i < 50; i++)
        {
            _repo["Evil1"]!.Next = 10000;
            await _engine.Evilness(CancellationToken.None);
        }

        await _bot.Received().SendMessageAsync("#test", Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task War_NoPlayers_StillRuns()
    {
        await _engine.War(CancellationToken.None);
        await _bot.Received().SendMessageAsync("#test",
            Arg.Is<string>(s => s.Contains("war between")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task War_WithPlayers_ModifiesTtl()
    {
        for (var i = 0; i < 8; i++)
        {
            _repo.Add(new Player
            {
                Name = $"P{i}", Nick = $"N{i}", Online = true,
                Level = 10, Next = 10000,
                X = i < 4 ? 100 : 400,
                Y = i % 2 == 0 ? 100 : 400,
            });
            _repo[$"P{i}"]!.Items[ItemSlot.Weapon] = new ItemLevel(50);
        }

        await _engine.War(CancellationToken.None);

        var anyChanged = _repo.All.Any(p => p.Next != 10000);
        Assert.True(anyChanged);
    }

    [Fact]
    public async Task FindItem_LowLevelPlayer_FindsItem()
    {
        _repo.Add(new Player
        {
            Name = "Hero", Nick = "HeroNick", Online = true,
            Level = 5, Next = 5000
        });

        await _engine.FindItem("Hero", CancellationToken.None);

        await _bot.Received().SendNoticeAsync("HeroNick", Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public void DropItem_AddsToMapItems()
    {
        var player = new Player { Name = "Test", X = 10, Y = 20 };
        _repo.Add(player);

        _engine.DropItem(player, ItemSlot.Weapon, new ItemLevel(15));

        var items = _mapItems.GetAt(10, 20);
        Assert.NotNull(items);
        Assert.Single(items);
        Assert.Equal(ItemSlot.Weapon, items[0].Type);
    }

    [Fact]
    public void DropItem_ZeroLevel_DoesNotDrop()
    {
        var player = new Player { Name = "Test", X = 10, Y = 20 };
        _repo.Add(player);

        _engine.DropItem(player, ItemSlot.Weapon, new ItemLevel(0));

        Assert.Null(_mapItems.GetAt(10, 20));
    }
}
