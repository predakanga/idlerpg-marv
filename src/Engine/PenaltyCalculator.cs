using Marv.Plugins.IdleRpg.Models;
using Microsoft.Extensions.Options;

namespace Marv.Plugins.IdleRpg.Engine;

/// <summary>
/// The type of penalty event.
/// </summary>
public enum PenaltyType
{
    /// <summary>Player quit IRC.</summary>
    Quit,

    /// <summary>Player changed nick.</summary>
    Nick,

    /// <summary>Player sent a PRIVMSG or NOTICE in the channel.</summary>
    Message,

    /// <summary>Player parted the channel.</summary>
    Part,

    /// <summary>Player was kicked from the channel.</summary>
    Kick,

    /// <summary>Player used the LOGOUT command.</summary>
    Logout,
}

/// <summary>
/// Pure penalty calculator matching the original bot's <c>penalize()</c> function.
/// </summary>
public sealed class PenaltyCalculator
{
    private readonly LevelCalculator _levelCalc;
    private readonly int _rpBase;
    private readonly int _limitPen;

    /// <summary>
    /// Creates a new penalty calculator from the plugin configuration.
    /// </summary>
    public PenaltyCalculator(LevelCalculator levelCalc, IOptions<IdleRpgConfig> config)
    {
        _levelCalc = levelCalc;
        _rpBase = config.Value.RpBase;
        _limitPen = config.Value.LimitPen;
    }

    /// <summary>
    /// Calculates the penalty for the given type and player level.
    /// For message/notice penalties, <paramref name="messageLength"/> is the
    /// length of the message text.
    /// </summary>
    /// <returns>The penalty in seconds, capped by <c>limitPen</c> if configured.</returns>
    public long CalculatePenalty(PenaltyType type, int level, int messageLength = 0)
    {
        var penTtl = _levelCalc.PenaltyTtl(level);
        long pen = type switch
        {
            PenaltyType.Quit => 20 * penTtl / _rpBase,
            PenaltyType.Nick => 30 * penTtl / _rpBase,
            PenaltyType.Message => (long)messageLength * penTtl / _rpBase,
            PenaltyType.Part => 200 * penTtl / _rpBase,
            PenaltyType.Kick => 250 * penTtl / _rpBase,
            PenaltyType.Logout => 20 * penTtl / _rpBase,
            _ => 0,
        };

        if (_limitPen > 0 && pen > _limitPen)
            pen = _limitPen;

        return pen;
    }
}
