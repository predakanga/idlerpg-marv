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
    /// <summary>All registered players.</summary>
    public required PlayerRepository Players { get; init; }

    /// <summary>Items lying on the map, keyed by "x:y" coordinate string.</summary>
    public Dictionary<string, List<MapItem>> MapItems { get; set; } = [];

    /// <summary>Current quest state.</summary>
    public Quest Quest { get; } = new();

    /// <summary>Pause mode: when true, database writes are suppressed.</summary>
    public bool PauseMode { get; set; }

    /// <summary>Silent mode override (0-3). Defaults from config.</summary>
    public SilentModeFlags SilentMode { get; set; }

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

    /// <summary>Modifier log writer (equivalent to Perl's clog()).</summary>
    public required ModifierLog ModLog { get; init; }

    /// <summary>Shared random number generator.</summary>
    public Random Rng { get; } = new();

    /// <summary>The game clock for time operations.</summary>
    public required IGameClock Clock { get; init; }


}
