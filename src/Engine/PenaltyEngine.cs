using Marv.Plugins.IdleRpg.Models;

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
/// Calculates and applies penalties to players for various actions,
/// matching the original bot's <c>penalize()</c> function.
/// </summary>
public sealed class PenaltyEngine
{
    private readonly LevelCalculator _levelCalc;
    private readonly int _rpBase;
    private readonly int _limitPen;

    /// <summary>
    /// Creates a new penalty engine with the given configuration.
    /// </summary>
    public PenaltyEngine(LevelCalculator levelCalc, int rpBase, int limitPen)
    {
        _levelCalc = levelCalc;
        _rpBase = rpBase;
        _limitPen = limitPen;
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

    /// <summary>
    /// Applies the penalty to the player, updating the appropriate penalty counter
    /// and the player's TTL. Sets the player offline for part/kick/quit/logout.
    /// </summary>
    /// <returns>The penalty amount applied in seconds.</returns>
    public long ApplyPenalty(Player player, PenaltyType type, int messageLength = 0)
    {
        var pen = CalculatePenalty(type, player.Level, messageLength);

        switch (type)
        {
            case PenaltyType.Quit:
                player.PenQuit += pen;
                player.Online = false;
                break;
            case PenaltyType.Nick:
                player.PenNick += pen;
                break;
            case PenaltyType.Message:
                player.PenMesg += pen;
                break;
            case PenaltyType.Part:
                player.PenPart += pen;
                player.Online = false;
                break;
            case PenaltyType.Kick:
                player.PenKick += pen;
                player.Online = false;
                break;
            case PenaltyType.Logout:
                player.PenLogout += pen;
                player.Online = false;
                break;
        }

        player.Next += pen;
        return pen;
    }
}
