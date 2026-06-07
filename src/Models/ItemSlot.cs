namespace Marv.Plugins.IdleRpg.Models;

/// <summary>
/// The ten equipment slots a player can hold items in.
/// Display names match the original IdleRPG strings exactly.
/// </summary>
public enum ItemSlot
{
    /// <summary>Ring slot.</summary>
    Ring,

    /// <summary>Amulet slot.</summary>
    Amulet,

    /// <summary>Charm slot.</summary>
    Charm,

    /// <summary>Weapon slot.</summary>
    Weapon,

    /// <summary>Helm slot.</summary>
    Helm,

    /// <summary>Tunic slot.</summary>
    Tunic,

    /// <summary>Pair of gloves slot.</summary>
    Gloves,

    /// <summary>Shield slot.</summary>
    Shield,

    /// <summary>Set of leggings slot.</summary>
    Leggings,

    /// <summary>Pair of boots slot.</summary>
    Boots,
}

/// <summary>
/// Extension methods for <see cref="ItemSlot"/>.
/// </summary>
public static class ItemSlotExtensions
{
    private static readonly string[] DisplayNames =
    [
        "ring",
        "amulet",
        "charm",
        "weapon",
        "helm",
        "tunic",
        "pair of gloves",
        "shield",
        "set of leggings",
        "pair of boots",
    ];

    private static readonly Dictionary<string, ItemSlot> NameToSlot = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ring"] = ItemSlot.Ring,
        ["amulet"] = ItemSlot.Amulet,
        ["charm"] = ItemSlot.Charm,
        ["weapon"] = ItemSlot.Weapon,
        ["helm"] = ItemSlot.Helm,
        ["tunic"] = ItemSlot.Tunic,
        ["pair of gloves"] = ItemSlot.Gloves,
        ["shield"] = ItemSlot.Shield,
        ["set of leggings"] = ItemSlot.Leggings,
        ["pair of boots"] = ItemSlot.Boots,
    };

    /// <summary>
    /// Returns the display name matching the original Perl bot's strings
    /// (e.g. "pair of gloves", "set of leggings").
    /// </summary>
    public static string DisplayName(this ItemSlot slot) => DisplayNames[(int)slot];

    /// <summary>
    /// Parses a display name string into an <see cref="ItemSlot"/>.
    /// </summary>
    public static bool TryParse(string name, out ItemSlot slot) => NameToSlot.TryGetValue(name, out slot);

    /// <summary>All item slots in enumeration order.</summary>
    public static readonly IReadOnlyList<ItemSlot> All =
    [
        ItemSlot.Ring, ItemSlot.Amulet, ItemSlot.Charm, ItemSlot.Weapon,
        ItemSlot.Helm, ItemSlot.Tunic, ItemSlot.Gloves, ItemSlot.Shield,
        ItemSlot.Leggings, ItemSlot.Boots,
    ];
}
