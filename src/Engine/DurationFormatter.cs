namespace Marv.Plugins.IdleRpg.Engine;

/// <summary>
/// Formats a number of seconds into a human-readable duration string,
/// matching the original bot's <c>duration()</c> function exactly.
/// Format: <c>"X day(s), HH:MM:SS"</c>.
/// </summary>
public static class DurationFormatter
{
    /// <summary>
    /// Formats seconds into a duration string.
    /// Negative or non-numeric values return <c>"NA (value)"</c>.
    /// </summary>
    public static string Format(long seconds)
    {
        if (seconds < 0)
            return $"NA ({seconds})";

        var days = seconds / 86400;
        var remainder = seconds % 86400;
        var hours = remainder / 3600;
        var minutes = (remainder % 3600) / 60;
        var secs = remainder % 60;

        var dayLabel = days == 1 ? "day" : "days";
        return $"{days} {dayLabel}, {hours:D2}:{minutes:D2}:{secs:D2}";
    }
}
