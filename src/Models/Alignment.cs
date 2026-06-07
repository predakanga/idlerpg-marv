namespace Marv.Plugins.IdleRpg.Models;

/// <summary>
/// Player alignment, affecting combat bonuses and alignment-specific events.
/// </summary>
public enum Alignment
{
    /// <summary>Neutral alignment (default).</summary>
    Neutral,

    /// <summary>Good alignment (+10% combat bonus, eligible for goodness events).</summary>
    Good,

    /// <summary>Evil alignment (-10% combat penalty, eligible for evilness events).</summary>
    Evil,
}

/// <summary>
/// Extension methods for <see cref="Alignment"/>.
/// </summary>
public static class AlignmentExtensions
{
    /// <summary>
    /// Returns the single-character code used in the database ("n", "g", "e").
    /// </summary>
    public static string ToCode(this Alignment alignment) => alignment switch
    {
        Alignment.Good => "g",
        Alignment.Evil => "e",
        _ => "n",
    };

    /// <summary>
    /// Returns the full display name ("neutral", "good", "evil").
    /// </summary>
    public static string ToDisplayName(this Alignment alignment) => alignment switch
    {
        Alignment.Good => "good",
        Alignment.Evil => "evil",
        _ => "neutral",
    };

    /// <summary>
    /// Parses a single-character code or full name into an <see cref="Alignment"/>.
    /// </summary>
    public static Alignment ParseAlignment(string s) => s.ToLowerInvariant() switch
    {
        "g" or "good" => Alignment.Good,
        "e" or "evil" => Alignment.Evil,
        _ => Alignment.Neutral,
    };
}
