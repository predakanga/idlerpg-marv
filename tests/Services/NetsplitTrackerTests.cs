using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Services;
using Xunit;

namespace Marv.Plugins.IdleRpg.Tests.Services;

public class NetsplitTrackerTests
{
    private readonly NetsplitTracker _tracker = new();

    [Fact]
    public void RecordSplit_TryGetSplit_RoundTrips()
    {
        _tracker.RecordSplit("nick!u@host", 1000, "Hero");
        var info = _tracker.TryGetSplit("nick!u@host");

        Assert.NotNull(info);
        Assert.Equal(1000, info.Value.Time);
        Assert.Equal("Hero", info.Value.Account);
    }

    [Fact]
    public void TryGetSplit_ReturnsNull_WhenNotFound()
    {
        Assert.Null(_tracker.TryGetSplit("nobody!u@host"));
    }

    [Fact]
    public void RemoveSplit_RemovesEntry()
    {
        _tracker.RecordSplit("nick!u@host", 1000, "Hero");
        _tracker.RemoveSplit("nick!u@host");
        Assert.Null(_tracker.TryGetSplit("nick!u@host"));
    }

    [Fact]
    public void GetExpiredSplits_ReturnsOnlyExpired()
    {
        _tracker.RecordSplit("old!u@host", 100, "OldPlayer");
        _tracker.RecordSplit("new!u@host", 900, "NewPlayer");

        var expired = _tracker.GetExpiredSplits(1000, 500);

        Assert.Single(expired);
        Assert.Equal("old!u@host", expired[0].Hostmask);
        Assert.Equal("OldPlayer", expired[0].Account);
    }

    [Fact]
    public void SnapshotOnlinePlayers_BuildsPrevOnlineAndMarksOffline()
    {
        var players = new Dictionary<string, Player>
        {
            ["Hero"] = new Player
            {
                Name = "Hero", Nick = "HeroNick", Online = true,
                UserHost = "HeroNick!user@hero.host",
            },
            ["Offline"] = new Player
            {
                Name = "Offline", Nick = "", Online = false,
                UserHost = "old!user@old.host",
            },
        };

        _tracker.SnapshotOnlinePlayers(players);

        Assert.True(_tracker.HasPrevOnline);
        Assert.Equal("Hero", _tracker.TryMatchPrevOnline("user@hero.host"));
        Assert.Null(_tracker.TryMatchPrevOnline("user@old.host"));
        Assert.False(players["Hero"].Online);
        Assert.Equal("", players["Hero"].Nick);
    }

    [Fact]
    public void ClearPrevOnline_ClearsEntries()
    {
        var players = new Dictionary<string, Player>
        {
            ["Hero"] = new Player { Name = "Hero", Nick = "H", Online = true, UserHost = "H!u@h" },
        };
        _tracker.SnapshotOnlinePlayers(players);

        _tracker.ClearPrevOnline();
        Assert.False(_tracker.HasPrevOnline);
    }

    [Theory]
    [InlineData("irc.server.one irc.server.two", true)]
    [InlineData("Client Quit", false)]
    [InlineData("Ping timeout", false)]
    [InlineData("irc.server.one/path irc.server.two", false)]
    [InlineData("irc.server.one irc.server.two/path", false)]
    [InlineData("single.server", false)]
    [InlineData("", false)]
    public void IsNetsplitQuit_DetectsCorrectly(string message, bool expected)
    {
        Assert.Equal(expected, NetsplitTracker.IsNetsplitQuit(message));
    }
}
