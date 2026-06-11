namespace Marv.Plugins.IdleRpg.Services;

/// <summary>Tracks channel presence and auto-set bans.</summary>
public sealed class ChannelTracker
{
    private readonly Dictionary<string, long> _onChan = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<string> _bans = [];

    /// <summary>Records a user joining the channel.</summary>
    public void TrackJoin(string nick, long joinTime) => _onChan[nick] = joinTime;

    /// <summary>Records a user leaving the channel.</summary>
    public void TrackLeave(string nick) => _onChan.Remove(nick);

    /// <summary>Updates tracking when a user changes nick.</summary>
    public void TrackNickChange(string oldNick, string newNick)
    {
        if (_onChan.Remove(oldNick, out var joinTime))
            _onChan[newNick] = joinTime;
    }

    /// <summary>Returns whether the nick is currently on the channel.</summary>
    public bool IsOnChannel(string nick) => _onChan.ContainsKey(nick);

    /// <summary>Returns the join time for a nick, or null if not on channel.</summary>
    public long? GetJoinTime(string nick) => _onChan.TryGetValue(nick, out var t) ? t : null;

    /// <summary>Records a ban mask to be removed later.</summary>
    public void AddBan(string mask) => _bans.Add(mask);

    /// <summary>Returns and clears all accumulated bans.</summary>
    public List<string> DrainBans()
    {
        var result = new List<string>(_bans);
        _bans.Clear();
        return result;
    }
}
