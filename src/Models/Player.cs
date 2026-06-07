namespace Marv.Plugins.IdleRpg.Models;

/// <summary>
/// Represents a registered IdleRPG player with all persistent state.
/// Field names and semantics match the original Perl bot's <c>%rps</c> hash.
/// </summary>
public sealed class Player
{
    /// <summary>Character/account name (the hash key in the original).</summary>
    public required string Name { get; set; }

    /// <summary>Hashed password (Unix crypt format).</summary>
    public string Pass { get; set; } = "";

    /// <summary>Whether this player has admin privileges.</summary>
    public bool IsAdmin { get; set; }

    /// <summary>Current level.</summary>
    public int Level { get; set; }

    /// <summary>Character class description (max 30 chars).</summary>
    public string Class { get; set; } = "";

    /// <summary>Seconds remaining until next level.</summary>
    public long Next { get; set; }

    /// <summary>Current IRC nickname (empty if offline).</summary>
    public string Nick { get; set; } = "";

    /// <summary>Current nick!user@host (empty if offline).</summary>
    public string UserHost { get; set; } = "";

    /// <summary>Whether the player is currently logged in and online.</summary>
    public bool Online { get; set; }

    /// <summary>Total seconds spent idling.</summary>
    public long Idled { get; set; }

    /// <summary>Current X position on the map.</summary>
    public int X { get; set; }

    /// <summary>Current Y position on the map.</summary>
    public int Y { get; set; }

    /// <summary>Cumulative penalty seconds from channel messages/notices.</summary>
    public long PenMesg { get; set; }

    /// <summary>Cumulative penalty seconds from nick changes.</summary>
    public long PenNick { get; set; }

    /// <summary>Cumulative penalty seconds from parting the channel.</summary>
    public long PenPart { get; set; }

    /// <summary>Cumulative penalty seconds from being kicked.</summary>
    public long PenKick { get; set; }

    /// <summary>Cumulative penalty seconds from quitting IRC.</summary>
    public long PenQuit { get; set; }

    /// <summary>Cumulative penalty seconds from quest failures.</summary>
    public long PenQuest { get; set; }

    /// <summary>Cumulative penalty seconds from the LOGOUT command.</summary>
    public long PenLogout { get; set; }

    /// <summary>Unix timestamp when the account was created.</summary>
    public long Created { get; set; }

    /// <summary>Unix timestamp of the last login.</summary>
    public long LastLogin { get; set; }

    /// <summary>Player alignment.</summary>
    public Alignment Alignment { get; set; } = Alignment.Neutral;

    /// <summary>
    /// Equipment items indexed by <see cref="ItemSlot"/>.
    /// Initialized with level 0 for all slots.
    /// </summary>
    public Dictionary<ItemSlot, ItemLevel> Items { get; set; } = CreateDefaultItems();

    /// <summary>Creates the default item set (all slots at level 0).</summary>
    public static Dictionary<ItemSlot, ItemLevel> CreateDefaultItems()
    {
        var items = new Dictionary<ItemSlot, ItemLevel>();
        foreach (var slot in ItemSlotExtensions.All)
            items[slot] = new ItemLevel(0);
        return items;
    }
}
