using Marv.Plugins.IdleRpg.Services;
using Xunit;

namespace Marv.Plugins.IdleRpg.Tests.Services;

public class ChannelTrackerTests
{
    private readonly ChannelTracker _tracker = new();

    [Fact]
    public void TrackJoin_AddsUser()
    {
        _tracker.TrackJoin("User", 100);
        Assert.True(_tracker.IsOnChannel("User"));
    }

    [Fact]
    public void IsOnChannel_CaseInsensitive()
    {
        _tracker.TrackJoin("TestNick", 123);
        Assert.True(_tracker.IsOnChannel("testnick"));
        Assert.True(_tracker.IsOnChannel("TESTNICK"));
    }

    [Fact]
    public void TrackLeave_RemovesUser()
    {
        _tracker.TrackJoin("User", 100);
        _tracker.TrackLeave("User");
        Assert.False(_tracker.IsOnChannel("User"));
    }

    [Fact]
    public void TrackNickChange_TransfersJoinTime()
    {
        _tracker.TrackJoin("OldNick", 100);
        _tracker.TrackNickChange("OldNick", "NewNick");

        Assert.False(_tracker.IsOnChannel("OldNick"));
        Assert.True(_tracker.IsOnChannel("NewNick"));
        Assert.Equal(100, _tracker.GetJoinTime("NewNick"));
    }

    [Fact]
    public void GetJoinTime_ReturnsNullForUnknown()
    {
        Assert.Null(_tracker.GetJoinTime("Nobody"));
    }

    [Fact]
    public void DrainBans_ReturnsAndClears()
    {
        _tracker.AddBan("*!*@host1");
        _tracker.AddBan("*!*@host2");

        var bans = _tracker.DrainBans();
        Assert.Equal(2, bans.Count);
        Assert.Contains("*!*@host1", bans);
        Assert.Contains("*!*@host2", bans);

        Assert.Empty(_tracker.DrainBans());
    }
}
