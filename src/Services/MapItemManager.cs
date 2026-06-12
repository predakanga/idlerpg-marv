using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Persistence;

namespace Marv.Plugins.IdleRpg.Services;

/// <summary>
/// Manages map items (dropped equipment), keyed by "x:y" coordinate string.
/// </summary>
public sealed class MapItemManager
{
    private Dictionary<string, List<MapItem>> _items;

    /// <summary>Creates a new instance, loading items from the given store.</summary>
    public MapItemManager(IItemStore store, IGameClock clock)
    {
        _items = store.Load(clock.Now);
    }

    /// <summary>Gets the items at a given position, or null if none.</summary>
    public List<MapItem>? GetAt(int x, int y)
    {
        var key = $"{x}:{y}";
        return _items.TryGetValue(key, out var list) ? list : null;
    }

    /// <summary>Adds an item at the given position.</summary>
    public void Add(int x, int y, MapItem item)
    {
        var key = $"{x}:{y}";
        if (!_items.TryGetValue(key, out var list))
        {
            list = [];
            _items[key] = list;
        }
        list.Add(item);
    }

    /// <summary>Removes an item at the given position and index.</summary>
    public void RemoveAt(int x, int y, int index)
    {
        var key = $"{x}:{y}";
        if (_items.TryGetValue(key, out var list))
            list.RemoveAt(index);
    }

    /// <summary>Removes the item list at a position if empty.</summary>
    public void CleanupEmpty(int x, int y)
    {
        var key = $"{x}:{y}";
        if (_items.TryGetValue(key, out var list) && list.Count == 0)
            _items.Remove(key);
    }

    /// <summary>All items on the map.</summary>
    public IEnumerable<(string Key, List<MapItem> Items)> All =>
        _items.Select(kv => (kv.Key, kv.Value));

    /// <summary>Replaces the entire items dictionary.</summary>
    public void ReplaceAll(Dictionary<string, List<MapItem>> items) =>
        _items = items;

    /// <summary>Gets a snapshot of the underlying dictionary for persistence.</summary>
    public Dictionary<string, List<MapItem>> ToDictionary() => _items;
}
