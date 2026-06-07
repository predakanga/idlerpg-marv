using Marv.Plugins.IdleRpg.Models;

namespace Marv.Plugins.IdleRpg.Persistence;

/// <summary>
/// Loads and saves the map item database in the original IdleRPG tab-separated format.
/// Each line has 5 fields: x, y, type, level, age (seconds since last degradation check).
/// </summary>
public static class ItemDatabase
{
    private const int FieldCount = 5;

    private static readonly string HeaderLine = string.Join("\t",
        "# x pos", "y pos", "type", "level", "age");

    /// <summary>
    /// Loads map items from the database file. Returns an empty dictionary
    /// if the file does not exist. Keys are "x:y" coordinate strings.
    /// </summary>
    /// <param name="path">Path to the item database file.</param>
    /// <param name="currentTime">Current Unix timestamp, used to compute lasttime from age.</param>
    public static Dictionary<string, List<MapItem>> Load(string path, long currentTime)
    {
        var items = new Dictionary<string, List<MapItem>>();

        if (!File.Exists(path))
            return items;

        foreach (var line in File.ReadLines(path))
        {
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#'))
                continue;

            var fields = line.Split('\t');
            if (fields.Length != FieldCount)
                throw new InvalidDataException(
                    $"Expected {FieldCount} fields but got {fields.Length} in item DB");

            var x = int.Parse(fields[0]);
            var y = int.Parse(fields[1]);
            var typeName = fields[2];
            var level = ItemLevel.Parse(fields[3]);
            var age = long.Parse(fields[4]);

            if (!ItemSlotExtensions.TryParse(typeName, out var slot))
                throw new InvalidDataException($"Unknown item type: {typeName}");

            var key = $"{x}:{y}";
            if (!items.ContainsKey(key))
                items[key] = [];

            items[key].Add(new MapItem
            {
                Type = slot,
                Level = level,
                LastTime = currentTime - age,
            });
        }

        return items;
    }

    /// <summary>
    /// Saves the map item database to disk, matching the original format exactly.
    /// </summary>
    /// <param name="path">Path to the item database file.</param>
    /// <param name="items">Map items keyed by "x:y" coordinate strings.</param>
    /// <param name="currentTime">Current Unix timestamp, used to compute age from lasttime.</param>
    public static void Save(string path, IReadOnlyDictionary<string, List<MapItem>> items, long currentTime)
    {
        using var writer = new StreamWriter(path);
        writer.WriteLine(HeaderLine);

        foreach (var (key, itemList) in items)
        {
            var coords = key.Split(':');
            var x = coords[0];
            var y = coords[1];

            foreach (var item in itemList)
            {
                writer.WriteLine(string.Join("\t",
                    x, y,
                    item.Type.DisplayName(),
                    item.Level,
                    currentTime - item.LastTime));
            }
        }
    }
}
