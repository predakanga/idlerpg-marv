using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Models;
using Xunit;

namespace Marv.Plugins.IdleRpg.Tests.Engine;

public class ItemEngineTests
{
    [Fact]
    public void ItemSum_AllZero_ReturnsZero()
    {
        var engine = new ItemEngine("bot");
        var player = new Player { Name = "test" };
        Assert.Equal(0, engine.ItemSum(player));
    }

    [Fact]
    public void ItemSum_WithItems_SumsLevels()
    {
        var engine = new ItemEngine("bot");
        var player = new Player { Name = "test" };
        player.Items[ItemSlot.Weapon] = new ItemLevel(50);
        player.Items[ItemSlot.Helm] = new ItemLevel(30);

        Assert.Equal(80, engine.ItemSum(player));
    }

    [Fact]
    public void ItemSum_ForBattle_GoodBonus()
    {
        var engine = new ItemEngine("bot");
        var player = new Player { Name = "test", Alignment = Alignment.Good };
        player.Items[ItemSlot.Weapon] = new ItemLevel(100);

        Assert.Equal(110, engine.ItemSum(player, forBattle: true));
    }

    [Fact]
    public void ItemSum_ForBattle_EvilPenalty()
    {
        var engine = new ItemEngine("bot");
        var player = new Player { Name = "test", Alignment = Alignment.Evil };
        player.Items[ItemSlot.Weapon] = new ItemLevel(100);

        Assert.Equal(90, engine.ItemSum(player, forBattle: true));
    }

    [Fact]
    public void BotItemSum_IsMaxPlusOne()
    {
        var engine = new ItemEngine("bot");
        var players = new Dictionary<string, Player>
        {
            ["a"] = new Player { Name = "a" },
            ["b"] = new Player { Name = "b" },
        };
        players["a"].Items[ItemSlot.Weapon] = new ItemLevel(50);
        players["b"].Items[ItemSlot.Weapon] = new ItemLevel(100);

        Assert.Equal(101, engine.BotItemSum(players));
    }

    [Theory]
    [InlineData(10, null, 9, null)]
    [InlineData(1, null, 0, null)]
    [InlineData(0, null, 0, null)]
    [InlineData(51, 'a', 50, 'a')]
    [InlineData(50, 'a', 49, null)]
    [InlineData(151, 'd', 150, 'd')]
    [InlineData(150, 'd', 149, null)]
    public void DowngradeItem_MatchesOriginal(int level, char? tag, int expectedLevel, char? expectedTag)
    {
        var result = ItemEngine.DowngradeItem(new ItemLevel(level, tag));
        Assert.Equal(expectedLevel, result.Level);
        Assert.Equal(expectedTag, result.Tag);
    }

    [Fact]
    public void RollItemLevel_ReturnsPositive()
    {
        var rng = new Random(42);
        var level = ItemEngine.RollItemLevel(10, rng);
        Assert.True(level >= 1);
    }

    [Fact]
    public void RandomSlot_ReturnsValidSlot()
    {
        var rng = new Random(42);
        for (var i = 0; i < 100; i++)
        {
            var slot = ItemEngine.RandomSlot(rng);
            Assert.Contains(slot, ItemSlotExtensions.All);
        }
    }
}
