using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg;

/// <summary>
/// Holds all mutable game state for the IdleRPG plugin, equivalent to
/// the global variables in the original Perl bot.
/// </summary>
public sealed class GameState
{
    /// <summary>All registered players, keyed by character name.</summary>
    public Dictionary<string, Player> Players { get; set; } = [];

    /// <summary>Items lying on the map, keyed by "x:y" coordinate string.</summary>
    public Dictionary<string, List<MapItem>> MapItems { get; set; } = [];

    /// <summary>Current quest state.</summary>
    public Quest Quest { get; } = new();

    /// <summary>Users currently on the game channel, keyed by nick, value is join time (Unix).</summary>
    public Dictionary<string, long> OnChan { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Netsplit tracking: nick!user@host -> (time, account name).</summary>
    public Dictionary<string, (long Time, string Account)> Splits { get; } = [];

    /// <summary>
    /// Pre-disconnect snapshot: user@host -> character name, for auto-login
    /// on reconnect. Populated by <see cref="SnapshotOnlinePlayers"/> and
    /// consumed/cleared after WHO-based matching on reconnect.
    /// </summary>
    public Dictionary<string, string> PrevOnline { get; } = [];

    /// <summary>Pause mode: when true, database writes are suppressed.</summary>
    public bool PauseMode { get; set; }

    /// <summary>Silent mode override (0-3). Defaults from config.</summary>
    public SilentModeFlags SilentMode { get; set; }

    /// <summary>Bans auto-set by the bot, to be removed after 1 hour.</summary>
    public List<string> Bans { get; } = [];

    /// <summary>Unix timestamp of the last registration (rate limiting).</summary>
    public long LastReg { get; set; }

    /// <summary>Count of registrations this period.</summary>
    public int Registrations { get; set; }

    /// <summary>
    /// Report counter in seconds, used for periodic events (top player reports,
    /// DB writes, ban removals, etc.).
    /// </summary>
    public long RpReport { get; set; }

    /// <summary>Previous value of <see cref="RpReport"/>.</summary>
    public long OldRpReport { get; set; }

    /// <summary>Unix timestamp of the last rpcheck() run.</summary>
    public long LastTime { get; set; } = 1;

    /// <summary>The bot's configured primary nickname.</summary>
    public string PrimNick { get; set; } = "";

    /// <summary>The level calculator instance.</summary>
    public required LevelCalculator LevelCalc { get; init; }

    /// <summary>The penalty engine instance.</summary>
    public required PenaltyEngine PenaltyEngine { get; init; }

    /// <summary>The item engine instance.</summary>
    public required ItemEngine ItemEngine { get; init; }

    /// <summary>Modifier log writer (equivalent to Perl's clog()).</summary>
    public required ModifierLog ModLog { get; init; }

    /// <summary>Shared random number generator.</summary>
    public Random Rng { get; } = new();

    /// <summary>The game clock for time operations.</summary>
    public required IGameClock Clock { get; init; }

    /// <summary>
    /// Finds the character name of the player logged in with the given IRC nick.
    /// Returns null if no online player uses that nick.
    /// </summary>
    public string? FindUser(string nick)
    {
        foreach (var (name, player) in Players)
        {
            if (player.Online && string.Equals(player.Nick, nick, StringComparison.OrdinalIgnoreCase))
                return name;
        }
        return null;
    }

    /// <summary>
    /// Returns true if the given character name has admin access.
    /// </summary>
    public bool HasAccess(string? username)
    {
        if (username is null || !Players.TryGetValue(username, out var player))
            return false;
        return player.IsAdmin;
    }

    /// <summary>
    /// Builds a snapshot of all online players' user@host into <see cref="PrevOnline"/>
    /// and marks them offline. Called at startup from the loaded database so that
    /// WHO-based auto-login can match them on reconnect. Because Marv tears down
    /// and reloads plugins on disconnect, the persisted online flags in the database
    /// file serve as the previous session's state.
    /// </summary>
    public void SnapshotOnlinePlayers()
    {
        PrevOnline.Clear();
        foreach (var (name, player) in Players)
        {
            if (!player.Online) continue;

            var atIndex = player.UserHost.IndexOf('!');
            var userHost = atIndex >= 0 ? player.UserHost[(atIndex + 1)..] : player.UserHost;
            PrevOnline[userHost] = name;
            player.Online = false;
            player.Nick = "";
        }
        OnChan.Clear();
    }
}
