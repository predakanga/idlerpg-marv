using Marv.Plugins.IdleRpg.Models;

namespace Marv.Plugins.IdleRpg.Services;

/// <summary>Tracks netsplit state and pre-disconnect snapshots for auto-login.</summary>
public sealed class NetsplitTracker
{
    private readonly Dictionary<string, (long Time, string Account)> _splits = [];
    private readonly Dictionary<string, string> _prevOnline = [];

    /// <summary>Records a netsplit departure.</summary>
    public void RecordSplit(string hostmask, long time, string account) =>
        _splits[hostmask] = (time, account);

    /// <summary>Returns split info for a hostmask, or null if not tracked.</summary>
    public (long Time, string Account)? TryGetSplit(string hostmask) =>
        _splits.TryGetValue(hostmask, out var info) ? info : null;

    /// <summary>Removes a split entry.</summary>
    public void RemoveSplit(string hostmask) => _splits.Remove(hostmask);

    /// <summary>Returns all splits that have exceeded the wait threshold.</summary>
    public List<(string Hostmask, string Account)> GetExpiredSplits(long now, int splitWait)
    {
        var expired = new List<(string, string)>();
        foreach (var (hostmask, (time, account)) in _splits)
        {
            if (now - time > splitWait)
                expired.Add((hostmask, account));
        }
        return expired;
    }

    /// <summary>
    /// Snapshots all online players' user@host for WHO-based auto-login,
    /// then marks them offline.
    /// </summary>
    public void SnapshotOnlinePlayers(Dictionary<string, Player> players)
    {
        _prevOnline.Clear();
        foreach (var (name, player) in players)
        {
            if (!player.Online) continue;

            var atIndex = player.UserHost.IndexOf('!');
            var userHost = atIndex >= 0 ? player.UserHost[(atIndex + 1)..] : player.UserHost;
            _prevOnline[userHost] = name;
            player.Online = false;
            player.Nick = "";
        }
    }

    /// <summary>Tries to match a user@host against the pre-disconnect snapshot.</summary>
    public string? TryMatchPrevOnline(string userHost) =>
        _prevOnline.TryGetValue(userHost, out var name) ? name : null;

    /// <summary>Whether there are any pre-disconnect entries to match.</summary>
    public bool HasPrevOnline => _prevOnline.Count > 0;

    /// <summary>Clears the pre-disconnect snapshot.</summary>
    public void ClearPrevOnline() => _prevOnline.Clear();

    /// <summary>Checks if a quit message looks like a netsplit.</summary>
    public static bool IsNetsplitQuit(string message)
    {
        var parts = message.Split(' ');
        return parts.Length == 2 &&
               parts[0].Contains('.') && !parts[0].Contains('/') &&
               parts[1].Contains('.') && !parts[1].Contains('/');
    }
}
