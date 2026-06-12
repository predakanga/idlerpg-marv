using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Persistence;

namespace Marv.Plugins.IdleRpg.Services;

/// <summary>
/// Wraps the player dictionary with indexed lookups and online-state management.
/// Maintains a secondary nick index for O(1) nick-to-player resolution.
/// </summary>
public sealed class PlayerRepository
{
    private Dictionary<string, Player> _players;
    private readonly Dictionary<string, string> _nickIndex = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Creates a new player repository, loading from the given store.</summary>
    public PlayerRepository(IPlayerStore store)
    {
        _players = store.Load();
        RebuildNickIndex();
    }

    /// <summary>
    /// Looks up a player by character name. Returns null if not found.
    /// </summary>
    public Player? this[string name] => _players.TryGetValue(name, out var p) ? p : null;

    /// <summary>O(1) nick lookup, replacing the old FindUser O(n) scan.</summary>
    public Player? FindByNick(string nick)
    {
        if (!_nickIndex.TryGetValue(nick, out var name)) return null;
        return _players.TryGetValue(name, out var p) ? p : null;
    }

    /// <summary>Case-insensitive existence check (for registration validation).</summary>
    public bool ExistsCaseInsensitive(string name) =>
        _players.Keys.Any(k => string.Equals(k, name, StringComparison.OrdinalIgnoreCase));

    /// <summary>Count of registrations since startup.</summary>
    public int Registrations { get; private set; }

    /// <summary>Adds a player to the repository.</summary>
    public void Add(Player player)
    {
        _players[player.Name] = player;
        Registrations++;
        if (player.Online && !string.IsNullOrEmpty(player.Nick))
            _nickIndex[player.Nick] = player.Name;
    }

    /// <summary>Removes a player by character name.</summary>
    public void Remove(string name)
    {
        if (_players.TryGetValue(name, out var player))
        {
            if (player.Online && !string.IsNullOrEmpty(player.Nick))
                _nickIndex.Remove(player.Nick);
            _players.Remove(name);
        }
    }

    /// <summary>Sets a player online and updates the nick index.</summary>
    public void SetOnline(string name, string nick, string userHost)
    {
        if (!_players.TryGetValue(name, out var player)) return;
        player.Online = true;
        player.Nick = nick;
        player.UserHost = userHost;
        _nickIndex[nick] = name;
    }

    /// <summary>Sets a player offline and removes them from the nick index.</summary>
    public void SetOffline(string name)
    {
        if (!_players.TryGetValue(name, out var player)) return;
        if (!string.IsNullOrEmpty(player.Nick))
            _nickIndex.Remove(player.Nick);
        player.Online = false;
        player.Nick = "";
    }

    /// <summary>Updates a player's nick, maintaining the index.</summary>
    public void UpdateNick(string name, string newNick, string newUserHost)
    {
        if (!_players.TryGetValue(name, out var player)) return;
        if (!string.IsNullOrEmpty(player.Nick))
            _nickIndex.Remove(player.Nick);
        player.Nick = newNick;
        player.UserHost = newUserHost;
        _nickIndex[newNick] = name;
    }

    /// <summary>All registered players.</summary>
    public IEnumerable<Player> All => _players.Values;

    /// <summary>All currently online players.</summary>
    public IEnumerable<Player> OnlinePlayers => _players.Values.Where(p => p.Online);

    /// <summary>Total number of registered players.</summary>
    public int Count => _players.Count;

    /// <summary>Number of currently online players.</summary>
    public int OnlineCount => _players.Values.Count(p => p.Online);

    /// <summary>Replaces the entire player dictionary (for RELOADDB).</summary>
    public void ReplaceAll(Dictionary<string, Player> players)
    {
        _players = players;
        RebuildNickIndex();
    }

    /// <summary>Returns a copy of the underlying dictionary (for persistence).</summary>
    public Dictionary<string, Player> ToDictionary() => _players;

    private void RebuildNickIndex()
    {
        _nickIndex.Clear();
        foreach (var (name, player) in _players)
        {
            if (player.Online && !string.IsNullOrEmpty(player.Nick))
                _nickIndex[player.Nick] = name;
        }
    }
}
