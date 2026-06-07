using System.Diagnostics.CodeAnalysis;

namespace Marv.Plugins.IdleRpg.Models;

/// <summary>
/// Represents an item's level and optional unique-item tag.
/// In the original bot, items are stored as strings like "75", "150d", "300g".
/// The numeric part is the level; the trailing letter (a-h) identifies a
/// unique/legendary item.
/// </summary>
public readonly record struct ItemLevel : IComparable<ItemLevel>
{
    /// <summary>The numeric level of the item.</summary>
    public int Level { get; }

    /// <summary>
    /// Optional unique-item tag character (a-h), or <c>null</c> for normal items.
    /// </summary>
    public char? Tag { get; }

    /// <summary>Creates an <see cref="ItemLevel"/> with the given level and optional tag.</summary>
    public ItemLevel(int level, char? tag = null)
    {
        Level = level;
        Tag = tag;
    }

    /// <summary>
    /// Parses a string like "75", "0", "150d" into an <see cref="ItemLevel"/>.
    /// </summary>
    public static ItemLevel Parse(string s)
    {
        if (TryParse(s, out var result))
            return result;
        throw new FormatException($"Invalid item level string: '{s}'");
    }

    /// <summary>
    /// Tries to parse a string into an <see cref="ItemLevel"/>.
    /// </summary>
    public static bool TryParse(string s, [NotNullWhen(true)] out ItemLevel result)
    {
        result = default;
        if (string.IsNullOrEmpty(s))
            return false;

        char? tag = null;
        var numPart = s;

        if (s.Length > 0 && char.IsLetter(s[^1]))
        {
            tag = s[^1];
            numPart = s[..^1];
        }

        if (!int.TryParse(numPart, out var level))
            return false;

        result = new ItemLevel(level, tag);
        return true;
    }

    /// <summary>
    /// Returns the string representation matching the original format (e.g. "75", "150d").
    /// </summary>
    public override string ToString() => Tag.HasValue ? $"{Level}{Tag}" : Level.ToString();

    /// <inheritdoc />
    public int CompareTo(ItemLevel other) => Level.CompareTo(other.Level);

    /// <summary>Greater-than comparison by level.</summary>
    public static bool operator >(ItemLevel left, ItemLevel right) => left.Level > right.Level;

    /// <summary>Less-than comparison by level.</summary>
    public static bool operator <(ItemLevel left, ItemLevel right) => left.Level < right.Level;

    /// <summary>Greater-than-or-equal comparison by level.</summary>
    public static bool operator >=(ItemLevel left, ItemLevel right) => left.Level >= right.Level;

    /// <summary>Less-than-or-equal comparison by level.</summary>
    public static bool operator <=(ItemLevel left, ItemLevel right) => left.Level <= right.Level;
}
