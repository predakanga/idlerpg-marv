using Marv.Plugins.IdleRpg.Models;

namespace Marv.Plugins.IdleRpg.Persistence;

/// <summary>Abstracts player database persistence.</summary>
public interface IPlayerStore
{
    /// <summary>
    /// Loads all players from the store. Returns an empty dictionary
    /// if the backing store does not exist.
    /// </summary>
    Dictionary<string, Player> Load();

    /// <summary>Saves all players to the store.</summary>
    void Save(Dictionary<string, Player> players);
}
