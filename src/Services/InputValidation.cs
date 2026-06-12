namespace Marv.Plugins.IdleRpg.Services;

/// <summary>Validation helpers for user input.</summary>
internal static class InputValidation
{
    /// <summary>Returns true if the string contains any control characters.</summary>
    public static bool HasControlCodes(string s) => s.Any(char.IsControl);

    /// <summary>Returns true if the string contains any non-printable characters.</summary>
    public static bool HasNonPrintable(string s) => s.Any(c => char.IsControl(c) || c > 126);
}
