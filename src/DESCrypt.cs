using System.Runtime.InteropServices;

namespace Marv.Plugins.IdleRpg;

/// <summary>
/// Unix crypt(3) wrapper for compatibility with existing IdleRPG databases
/// that store passwords hashed with Perl's <c>crypt()</c>.
/// </summary>
/// <remarks>
/// Uses the system's native crypt(3) via P/Invoke. This only works on
/// Linux/macOS. For Windows development, passwords hashed with the
/// SHA-256 scheme are used instead.
/// </remarks>
internal static class DESCrypt
{
    [DllImport("libcrypt.so.1", EntryPoint = "crypt", CharSet = CharSet.Ansi)]
    private static extern IntPtr CryptLinux(string key, string salt);

    [DllImport("libSystem.B.dylib", EntryPoint = "crypt", CharSet = CharSet.Ansi)]
    private static extern IntPtr CryptMacOS(string key, string salt);

    /// <summary>
    /// Unix crypt(3). Returns the hashed password string.
    /// </summary>
    public static string Crypt(string password, string salt)
    {
        IntPtr result;
        if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            result = CryptMacOS(password, salt);
        else
            result = CryptLinux(password, salt);

        return Marshal.PtrToStringAnsi(result)
            ?? throw new InvalidOperationException("crypt(3) returned null");
    }
}
