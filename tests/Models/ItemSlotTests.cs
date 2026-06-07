using Marv.Plugins.IdleRpg.Models;
using Xunit;

namespace Marv.Plugins.IdleRpg.Tests.Models;

public class ItemSlotTests
{
    [Theory]
    [InlineData(ItemSlot.Ring, "ring")]
    [InlineData(ItemSlot.Gloves, "pair of gloves")]
    [InlineData(ItemSlot.Leggings, "set of leggings")]
    [InlineData(ItemSlot.Boots, "pair of boots")]
    public void DisplayName_MatchesOriginal(ItemSlot slot, string expected)
    {
        Assert.Equal(expected, slot.DisplayName());
    }

    [Theory]
    [InlineData("ring", ItemSlot.Ring)]
    [InlineData("pair of gloves", ItemSlot.Gloves)]
    [InlineData("PAIR OF GLOVES", ItemSlot.Gloves)]
    public void TryParse_ValidNames(string name, ItemSlot expected)
    {
        Assert.True(ItemSlotExtensions.TryParse(name, out var result));
        Assert.Equal(expected, result);
    }

    [Fact]
    public void TryParse_InvalidName_ReturnsFalse()
    {
        Assert.False(ItemSlotExtensions.TryParse("sword", out _));
    }

    [Fact]
    public void All_HasTenSlots()
    {
        Assert.Equal(10, ItemSlotExtensions.All.Count);
    }
}
