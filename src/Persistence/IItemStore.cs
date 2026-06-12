using Marv.Plugins.IdleRpg.Models;

namespace Marv.Plugins.IdleRpg.Persistence;

/// <summary>Abstracts map item database persistence.</summary>
public interface IItemStore
{
    /// <summary>
    /// Loads all map items from the store. Returns an empty dictionary
    /// if the backing store does not exist.
    /// </summary>
    Dictionary<string, List<MapItem>> Load(long currentTime);

    /// <summary>Saves all map items to the store.</summary>
    void Save(Dictionary<string, List<MapItem>> items, long currentTime);
}
