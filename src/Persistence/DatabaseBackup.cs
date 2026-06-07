namespace Marv.Plugins.IdleRpg.Persistence;

/// <summary>
/// Handles database backup by copying DB files to a <c>.dbbackup/</c> directory
/// with a Unix timestamp suffix, matching the original bot's behavior.
/// </summary>
public static class DatabaseBackup
{
    private const string BackupDir = ".dbbackup";

    /// <summary>
    /// Copies the player and item database files to the backup directory.
    /// Creates the backup directory if it does not exist.
    /// </summary>
    /// <param name="dbFile">Path to the player database file.</param>
    /// <param name="itemDbFile">Path to the item database file.</param>
    /// <param name="timestamp">Unix timestamp to append to backup filenames.</param>
    public static void Backup(string dbFile, string itemDbFile, long timestamp)
    {
        Directory.CreateDirectory(BackupDir);

        if (File.Exists(dbFile))
            File.Copy(dbFile, Path.Combine(BackupDir, $"{dbFile}{timestamp}"), overwrite: true);

        if (File.Exists(itemDbFile))
            File.Copy(itemDbFile, Path.Combine(BackupDir, $"{itemDbFile}{timestamp}"), overwrite: true);
    }
}
