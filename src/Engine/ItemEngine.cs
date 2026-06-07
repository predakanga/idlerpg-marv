using Marv.Plugins.IdleRpg.Models;

namespace Marv.Plugins.IdleRpg.Engine;

/// <summary>
/// Item-related calculations: sum, finding, exchanging, dropping, degradation.
/// Matches the original bot's item functions.
/// </summary>
public sealed class ItemEngine
{
    private readonly string _botNick;

    /// <summary>
    /// Creates a new item engine.
    /// </summary>
    /// <param name="botNick">The bot's primary nickname, used for the "bot opponent" item sum.</param>
    public ItemEngine(string botNick)
    {
        _botNick = botNick;
    }

    /// <summary>
    /// Calculates the sum of all item levels for a player.
    /// When <paramref name="forBattle"/> is true, alignment modifiers apply:
    /// good = +10%, evil = -10%.
    /// </summary>
    public int ItemSum(Player player, bool forBattle = false)
    {
        var sum = 0;
        foreach (var (_, itemLevel) in player.Items)
            sum += itemLevel.Level;

        if (forBattle)
        {
            return player.Alignment switch
            {
                Alignment.Evil => (int)(sum * 0.9),
                Alignment.Good => (int)(sum * 1.1),
                _ => sum,
            };
        }

        return sum;
    }

    /// <summary>
    /// Returns the item sum for the bot as an opponent: max of all players' sums + 1.
    /// </summary>
    public int BotItemSum(IReadOnlyDictionary<string, Player> players)
    {
        var max = 0;
        foreach (var (_, player) in players)
        {
            var sum = ItemSum(player);
            if (sum > max) max = sum;
        }
        return max + 1;
    }

    /// <summary>
    /// Downgrades an item level by 1, removing the unique tag if it reaches
    /// the tag's minimum level. Matches the original <c>downgrade_item()</c>.
    /// </summary>
    public static ItemLevel DowngradeItem(ItemLevel item)
    {
        var minLevels = new Dictionary<char, int>
        {
            ['a'] = 50, ['h'] = 50, ['b'] = 75, ['d'] = 150,
            ['e'] = 175, ['f'] = 250, ['g'] = 300,
        };

        var tag = item.Tag;
        var level = item.Level;

        if (tag.HasValue && minLevels.TryGetValue(tag.Value, out var minLevel) && level == minLevel)
            tag = null;

        if (level > 0)
            level--;

        return new ItemLevel(level, tag);
    }

    /// <summary>
    /// Generates a random item level for a player who just leveled up.
    /// Matches the original <c>find_item()</c> level generation algorithm.
    /// </summary>
    public static int RollItemLevel(int playerLevel, Random rng)
    {
        var level = 1;
        var maxRoll = (int)(playerLevel * 1.5);
        for (var num = 1; num <= maxRoll; num++)
        {
            if (rng.NextDouble() < 1.0 / Math.Pow(1.4, num / 4.0))
                level = num;
        }
        return level;
    }

    /// <summary>
    /// Picks a random item slot.
    /// </summary>
    public static ItemSlot RandomSlot(Random rng)
    {
        return ItemSlotExtensions.All[rng.Next(ItemSlotExtensions.All.Count)];
    }
}
