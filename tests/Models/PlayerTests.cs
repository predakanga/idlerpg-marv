using Marv.Plugins.IdleRpg.Models;
using Xunit;

namespace Marv.Plugins.IdleRpg.Tests.Models;

public class PlayerTests
{
    [Fact]
    public void NewPlayer_HasAllItemSlots()
    {
        var player = new Player { Name = "test" };
        Assert.Equal(10, player.Items.Count);
        foreach (var slot in ItemSlotExtensions.All)
        {
            Assert.True(player.Items.ContainsKey(slot));
            Assert.Equal(0, player.Items[slot].Level);
        }
    }

    [Fact]
    public void DefaultValues_MatchOriginal()
    {
        var player = new Player { Name = "test" };
        Assert.False(player.IsAdmin);
        Assert.Equal(0, player.Level);
        Assert.Equal(Alignment.Neutral, player.Alignment);
        Assert.False(player.Online);
        Assert.Equal("", player.Nick);
        Assert.Equal("", player.UserHost);
    }
}
