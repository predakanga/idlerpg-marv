namespace Marv.Plugins.IdleRpg.Engine;

/// <summary>
/// Calculates time-to-level and penalty scaling, matching the original
/// <c>ttl()</c> and <c>penttl()</c> functions.
/// </summary>
public sealed class LevelCalculator
{
    private readonly int _rpBase;
    private readonly double _rpStep;
    private readonly double _rpPenStep;

    /// <summary>
    /// Creates a new calculator with the given configuration values.
    /// </summary>
    /// <param name="rpBase">Base time in seconds (default 600).</param>
    /// <param name="rpStep">Level-up exponent (default 1.16).</param>
    /// <param name="rpPenStep">Penalty exponent (default 1.14).</param>
    public LevelCalculator(int rpBase, double rpStep, double rpPenStep)
    {
        _rpBase = rpBase;
        _rpStep = rpStep;
        _rpPenStep = rpPenStep;
    }

    /// <summary>
    /// Returns the time-to-level for the given level.
    /// For levels 0-60: <c>rpBase * rpStep^level</c>.
    /// For levels above 60: <c>rpBase * rpStep^60 + 86400 * (level - 60)</c>.
    /// </summary>
    public long Ttl(int level)
    {
        if (level <= 60)
            return (long)(_rpBase * Math.Pow(_rpStep, level));

        return (long)(_rpBase * Math.Pow(_rpStep, 60)) + 86400L * (level - 60);
    }

    /// <summary>
    /// Returns the penalty time-to-level scaling for the given level.
    /// Uses the same formula as <see cref="Ttl"/> but with <c>rpPenStep</c>
    /// instead of <c>rpStep</c>.
    /// </summary>
    public long PenaltyTtl(int level)
    {
        if (level <= 60)
            return (long)(_rpBase * Math.Pow(_rpPenStep, level));

        return (long)(_rpBase * Math.Pow(_rpPenStep, 60)) + 86400L * (level - 60);
    }
}
