using Marv.Plugins.IdleRpg.Models;

namespace Marv.Plugins.IdleRpg.Persistence;

/// <summary>Abstracts player database persistence.</summary>
public interface IPlayerStore
{
    /// <summary>Loads all players from the store.</summary>
    Dictionary<string, Player> Load();

    /// <summary>Saves all players to the store.</summary>
    void Save(Dictionary<string, Player> players);
}
