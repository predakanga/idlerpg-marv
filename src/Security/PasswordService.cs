using System.Security.Cryptography;
using System.Text;

namespace Marv.Plugins.IdleRpg.Security;

/// <summary>
/// Handles password hashing and verification, supporting both SHA-256
/// (new installs) and Unix crypt (legacy database compatibility).
/// </summary>
public sealed class PasswordService
{
    /// <summary>Hashes a password using SHA-256 with a random salt.</summary>
    public string HashPassword(string password)
    {
        var salt = GenerateSalt();
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(salt + password));
        return $"$sha256${salt}${Convert.ToBase64String(hash)}";
    }

    /// <summary>Verifies a password against a stored hash.</summary>
    public bool VerifyPassword(string password, string stored)
    {
        if (stored.StartsWith("$sha256$"))
        {
            var parts = stored.Split('$');
            if (parts.Length != 4) return false;
            var salt = parts[2];
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(salt + password));
            return parts[3] == Convert.ToBase64String(hash);
        }

        return UnixCrypt(password, stored) == stored;
    }

    private static string GenerateSalt()
    {
        const string chars = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789/.";
        var rng = new Random();
        return new string([chars[rng.Next(chars.Length)], chars[rng.Next(chars.Length)]]);
    }

    private static string UnixCrypt(string password, string salt)
    {
        return DESCrypt.Crypt(password, salt[..2]);
    }
}
