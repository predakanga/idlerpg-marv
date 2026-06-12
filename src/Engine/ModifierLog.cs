using Microsoft.Extensions.Options;

namespace Marv.Plugins.IdleRpg.Engine;

/// <summary>
/// Appends timestamped game event messages to the modifier log file,
/// equivalent to <c>clog()</c> in the original Perl.
/// </summary>
public sealed class ModifierLog
{
    private readonly string? _path;

    /// <summary>Creates a modifier log writer from the plugin configuration.</summary>
    public ModifierLog(IOptions<IdleRpgConfig> config)
    {
        var path = config.Value.ModsFile;
        _path = string.IsNullOrEmpty(path) ? null : path;
    }

    /// <summary>Appends a timestamped line to the modifier log.</summary>
    public void Append(string message)
    {
        if (_path is null) return;
        var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        File.AppendAllText(_path, $"[{timestamp}] {message}\n");
    }
}
