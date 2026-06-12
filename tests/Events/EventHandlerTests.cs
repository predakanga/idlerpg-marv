using Marv.Core.Events;
using Marv.Core.Platform;
using Marv.Core.Protocol;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Events;
using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Services;
using Marv.Plugins.IdleRpg.Tests.Services;
using NSubstitute;
using Xunit;

namespace Marv.Plugins.IdleRpg.Tests.Events;

public class JoinHandlerTests
{
    private readonly IBot _bot;
    private readonly IdleRpgConfig _config;
    private readonly GameState _state;
    private readonly TestGameClock _testClock;
    private readonly ChannelTracker _channelTracker;
    private readonly NetsplitTracker _netsplitTracker;
    private readonly JoinHandler _handler;

    public JoinHandlerTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        _config = new IdleRpgConfig
        {
            BotChan = "#test", RpBase = 600, DetectSplits = true,
            SplitWait = 900, VoiceOnLogin = true, AutoLogin = true,
        };
        var levelCalc = new LevelCalculator(_config.RpBase, _config.RpStep, _config.RpPenStep);

        _testClock = new TestGameClock();
        _state = new GameState
        {
            Clock = _testClock,
            Players = new PlayerRepository(),
            LevelCalc = levelCalc,
            ModLog = new ModifierLog(null),
            PrimNick = "IdleBot",
        };

        var messenger = new ChannelMessenger(_bot, _config, _state.ModLog, _state);
        _channelTracker = new ChannelTracker();
        _netsplitTracker = new NetsplitTracker();
        _handler = new JoinHandler(_state, _config, _bot, messenger, _channelTracker, _netsplitTracker);
    }

    private static IUser MakeUser(string nick, string hostmask)
    {
        var user = Substitute.For<IUser>();
        user.Nick.Returns(nick);
        user.Hostmask.Returns(hostmask);
        return user;
    }

    private static IChannel MakeChannel(string name)
    {
        var chan = Substitute.For<IChannel>();
        chan.Name.Returns(name);
        return chan;
    }

    [Fact]
    public async Task AddsToOnChan()
    {
        var evt = new UserJoinedEvent
        {
            RawMessage = new IrcMessage("JOIN", []),
            User = MakeUser("NewUser", "NewUser!u@host"),
            Channel = MakeChannel("#test"),
        };
        await _handler.Handle(evt, CancellationToken.None);

        Assert.True(_channelTracker.IsOnChannel("NewUser"));
    }

    [Fact]
    public async Task NetsplitRejoin_RestoresPlayer()
    {
        _state.Players.Add(new Player
        {
            Name = "Hero", Nick = "OldNick", Online = false,
            UserHost = "OldNick!u@split.host", Level = 10, Class = "Warrior",
        });
        _netsplitTracker.RecordSplit("OldNick!u@split.host", _testClock.Now - 10, "Hero");

        var evt = new UserJoinedEvent
        {
            RawMessage = new IrcMessage("JOIN", []),
            User = MakeUser("Hero", "OldNick!u@split.host"),
            Channel = MakeChannel("#test"),
        };
        await _handler.Handle(evt, CancellationToken.None);

        Assert.True(_state.Players["Hero"]!.Online);
        Assert.Null(_netsplitTracker.TryGetSplit("OldNick!u@split.host"));
        await _bot.Received(1).GiveVoiceAsync("#test", "Hero", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AutoLogin_MatchesByHostmask()
    {
        _state.Players.Add(new Player
        {
            Name = "Hero", Nick = "OldNick", Online = false,
            UserHost = "NewNick!u@my.host", Level = 5, Class = "Mage", Next = 5000,
        });

        var evt = new UserJoinedEvent
        {
            RawMessage = new IrcMessage("JOIN", []),
            User = MakeUser("NewNick", "NewNick!u@my.host"),
            Channel = MakeChannel("#test"),
        };
        await _handler.Handle(evt, CancellationToken.None);

        Assert.True(_state.Players["Hero"]!.Online);
        Assert.Equal("NewNick", _state.Players["Hero"]!.Nick);
        await _bot.Received(1).GiveVoiceAsync("#test", "NewNick", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task BotSelf_WhoAutoLogin_MatchesPrevOnline()
    {
        _state.Players.Add(new Player
        {
            Name = "Hero", Nick = "OldNick", Online = true,
            UserHost = "OldNick!user@hero.host", Level = 5, Class = "Mage", Next = 5000,
        });
        _netsplitTracker.SnapshotOnlinePlayers(_state.Players);

        _bot.SendAndAwaitAsync(Arg.Any<IrcMessage>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<IrcMessage>>(
            [
                new IrcMessage(null, null, "352",
                    ["IdleBot", "#test", "user", "hero.host", "irc.server", "HeroNick", "H", "0 realname"]),
                new IrcMessage(null, null, "315",
                    ["IdleBot", "#test", "End of WHO list"]),
            ]));

        var evt = new UserJoinedEvent
        {
            RawMessage = new IrcMessage("JOIN", []),
            User = MakeUser("IdleBot", "IdleBot!bot@bot.host"),
            Channel = MakeChannel("#test"),
        };
        await _handler.Handle(evt, CancellationToken.None);

        Assert.True(_state.Players["Hero"]!.Online);
        Assert.Equal("HeroNick", _state.Players["Hero"]!.Nick);
        Assert.Equal("HeroNick!user@hero.host", _state.Players["Hero"]!.UserHost);
        Assert.False(_netsplitTracker.HasPrevOnline);

        await _bot.Received().SetModeAsync("#test", "+v", "HeroNick", Arg.Any<CancellationToken>());
        await _bot.Received().SendMessageAsync("#test",
            Arg.Is<string>(s => s.Contains("1 user automatically logged in")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task BotSelf_WhoAutoLogin_NoMatchesNoPrevOnline()
    {
        var evt = new UserJoinedEvent
        {
            RawMessage = new IrcMessage("JOIN", []),
            User = MakeUser("IdleBot", "IdleBot!bot@bot.host"),
            Channel = MakeChannel("#test"),
        };
        await _handler.Handle(evt, CancellationToken.None);

        await _bot.DidNotReceive().SendAndAwaitAsync(Arg.Any<IrcMessage>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task BotSelf_WhoAutoLogin_BatchesVoice()
    {
        _config.ModesPerLine = 2;

        _state.Players.Add(new Player { Name = "Hero1", Level = 1, Class = "A", Next = 100, Online = true, Nick = "N1", UserHost = "N1!u1@h1" });
        _state.Players.Add(new Player { Name = "Hero2", Level = 2, Class = "B", Next = 200, Online = true, Nick = "N2", UserHost = "N2!u2@h2" });
        _state.Players.Add(new Player { Name = "Hero3", Level = 3, Class = "C", Next = 300, Online = true, Nick = "N3", UserHost = "N3!u3@h3" });
        _netsplitTracker.SnapshotOnlinePlayers(_state.Players);

        _bot.SendAndAwaitAsync(Arg.Any<IrcMessage>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<IrcMessage>>(
            [
                new IrcMessage(null, null, "352", ["IdleBot", "#test", "u1", "h1", "srv", "Nick1", "H", "0 r"]),
                new IrcMessage(null, null, "352", ["IdleBot", "#test", "u2", "h2", "srv", "Nick2", "H", "0 r"]),
                new IrcMessage(null, null, "352", ["IdleBot", "#test", "u3", "h3", "srv", "Nick3", "H", "0 r"]),
                new IrcMessage(null, null, "315", ["IdleBot", "#test", "End of WHO list"]),
            ]));

        var evt = new UserJoinedEvent
        {
            RawMessage = new IrcMessage("JOIN", []),
            User = MakeUser("IdleBot", "IdleBot!bot@bot.host"),
            Channel = MakeChannel("#test"),
        };
        await _handler.Handle(evt, CancellationToken.None);

        Assert.True(_state.Players["Hero1"]!.Online);
        Assert.True(_state.Players["Hero2"]!.Online);
        Assert.True(_state.Players["Hero3"]!.Online);

        await _bot.Received(2).SetModeAsync("#test", Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
        await _bot.Received().SendMessageAsync("#test",
            Arg.Is<string>(s => s.Contains("3 users automatically logged in")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task BotSelf_WhoAutoLogin_UnmatchedUsersIgnored()
    {
        _state.Players.Add(new Player
        {
            Name = "Hero", Nick = "OldNick", Online = true,
            UserHost = "OldNick!user@hero.host", Level = 5, Class = "Mage", Next = 5000,
        });
        _netsplitTracker.SnapshotOnlinePlayers(_state.Players);

        _bot.SendAndAwaitAsync(Arg.Any<IrcMessage>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<IrcMessage>>(
            [
                new IrcMessage(null, null, "352",
                    ["IdleBot", "#test", "other", "other.host", "srv", "OtherNick", "H", "0 r"]),
                new IrcMessage(null, null, "315",
                    ["IdleBot", "#test", "End of WHO list"]),
            ]));

        var evt = new UserJoinedEvent
        {
            RawMessage = new IrcMessage("JOIN", []),
            User = MakeUser("IdleBot", "IdleBot!bot@bot.host"),
            Channel = MakeChannel("#test"),
        };
        await _handler.Handle(evt, CancellationToken.None);

        Assert.False(_state.Players["Hero"]!.Online);
        Assert.False(_netsplitTracker.HasPrevOnline);

        await _bot.DidNotReceive().SetModeAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }
}

public class QuitHandlerTests
{
    private readonly IBot _bot;
    private readonly GameState _state;
    private readonly TestGameClock _testClock;
    private readonly ChannelTracker _channelTracker;
    private readonly NetsplitTracker _netsplitTracker;
    private readonly QuitHandler _handler;

    public QuitHandlerTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var config = new IdleRpgConfig
        {
            BotChan = "#test", RpBase = 600, DetectSplits = true, SplitWait = 900,
        };
        var levelCalc = new LevelCalculator(config.RpBase, config.RpStep, config.RpPenStep);
        var penaltyCalc = new PenaltyCalculator(levelCalc, config.RpBase, config.LimitPen);

        _testClock = new TestGameClock();
        _state = new GameState
        {
            Clock = _testClock,
            Players = new PlayerRepository(),
            LevelCalc = levelCalc,
            ModLog = new ModifierLog(null),
            PrimNick = "IdleBot",
        };

        var messenger = new ChannelMessenger(_bot, config, _state.ModLog, _state);
        _channelTracker = new ChannelTracker();
        _netsplitTracker = new NetsplitTracker();
        var questEngine = new QuestEngine(_state, config, messenger, []);
        _handler = new QuitHandler(_state, config, _bot, questEngine, penaltyCalc, _channelTracker, _netsplitTracker);
    }

    private static IUser MakeUser(string nick, string hostmask)
    {
        var user = Substitute.For<IUser>();
        user.Nick.Returns(nick);
        user.Hostmask.Returns(hostmask);
        return user;
    }

    [Fact]
    public async Task AppliesPenalty()
    {
        _state.Players.Add(new Player
        {
            Name = "Hero", Nick = "HeroNick", Online = true, Level = 5, Next = 5000,
        });
        _channelTracker.TrackJoin("HeroNick", _testClock.Now - 100);

        var evt = new UserQuitEvent
        {
            RawMessage = new IrcMessage("QUIT", []),
            User = MakeUser("HeroNick", "HeroNick!u@host"),
            Reason = "Client Quit", AffectedChannels = [],
        };
        await _handler.Handle(evt, CancellationToken.None);

        Assert.True(_state.Players["Hero"]!.Next > 5000);
        Assert.False(_channelTracker.IsOnChannel("HeroNick"));
    }

    [Fact]
    public async Task NetsplitDetected_DoesNotPenalize()
    {
        _state.Players.Add(new Player
        {
            Name = "Hero", Nick = "HeroNick", Online = true,
            UserHost = "HeroNick!u@host", Level = 5, Next = 5000,
        });
        _channelTracker.TrackJoin("HeroNick", _testClock.Now - 100);

        var evt = new UserQuitEvent
        {
            RawMessage = new IrcMessage("QUIT", []),
            User = MakeUser("HeroNick", "HeroNick!u@host"),
            Reason = "irc.server.one irc.server.two", AffectedChannels = [],
        };
        await _handler.Handle(evt, CancellationToken.None);

        Assert.Equal(5000, _state.Players["Hero"]!.Next);
        Assert.NotNull(_netsplitTracker.TryGetSplit("HeroNick!u@host"));
    }

    [Fact]
    public void CheckSplits_ExpiresOldSplits()
    {
        _state.Players.Add(new Player
        {
            Name = "Hero", Nick = "HeroNick", Online = true, Level = 5, Next = 5000,
        });
        _netsplitTracker.RecordSplit("HeroNick!u@host", _testClock.Now - 1000, "Hero");

        _handler.CheckSplits();

        Assert.Null(_netsplitTracker.TryGetSplit("HeroNick!u@host"));
        Assert.True(_state.Players["Hero"]!.Next > 5000);
    }
}

public class PartHandlerTests
{
    private readonly IBot _bot;
    private readonly GameState _state;
    private readonly TestGameClock _testClock;
    private readonly ChannelTracker _channelTracker;
    private readonly PartHandler _handler;

    public PartHandlerTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var config = new IdleRpgConfig { BotChan = "#test", RpBase = 600 };
        var levelCalc = new LevelCalculator(config.RpBase, config.RpStep, config.RpPenStep);
        var penaltyCalc = new PenaltyCalculator(levelCalc, config.RpBase, config.LimitPen);

        _testClock = new TestGameClock();
        _state = new GameState
        {
            Clock = _testClock,
            Players = new PlayerRepository(),
            LevelCalc = levelCalc,
            ModLog = new ModifierLog(null),
            PrimNick = "IdleBot",
        };

        var messenger = new ChannelMessenger(_bot, config, _state.ModLog, _state);
        _channelTracker = new ChannelTracker();
        var questEngine = new QuestEngine(_state, config, messenger, []);
        _handler = new PartHandler(_state, questEngine, penaltyCalc, _bot, _channelTracker);
    }

    private static IUser MakeUser(string nick, string hostmask)
    {
        var user = Substitute.For<IUser>();
        user.Nick.Returns(nick);
        user.Hostmask.Returns(hostmask);
        return user;
    }

    private static IChannel MakeChannel(string name)
    {
        var chan = Substitute.For<IChannel>();
        chan.Name.Returns(name);
        return chan;
    }

    [Fact]
    public async Task AppliesPenaltyAndNotifies()
    {
        _state.Players.Add(new Player
        {
            Name = "Hero", Nick = "HeroNick", Online = true, Level = 5, Next = 5000,
        });
        _channelTracker.TrackJoin("HeroNick", _testClock.Now - 100);

        var evt = new UserPartedEvent
        {
            RawMessage = new IrcMessage("PART", []),
            User = MakeUser("HeroNick", "HeroNick!u@host"),
            Channel = MakeChannel("#test"),
        };
        await _handler.Handle(evt, CancellationToken.None);

        Assert.True(_state.Players["Hero"]!.Next > 5000);
        Assert.False(_channelTracker.IsOnChannel("HeroNick"));
        await _bot.Received(1).SendNoticeAsync("HeroNick", Arg.Is<string>(s => s.Contains("Penalty")), Arg.Any<CancellationToken>());
    }
}

public class NickChangeHandlerTests
{
    private readonly IBot _bot;
    private readonly GameState _state;
    private readonly TestGameClock _testClock;
    private readonly ChannelTracker _channelTracker;
    private readonly NickChangeHandler _handler;

    public NickChangeHandlerTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var config = new IdleRpgConfig { BotChan = "#test", RpBase = 600 };
        var levelCalc = new LevelCalculator(config.RpBase, config.RpStep, config.RpPenStep);
        var penaltyCalc = new PenaltyCalculator(levelCalc, config.RpBase, config.LimitPen);

        _testClock = new TestGameClock();
        _state = new GameState
        {
            Clock = _testClock,
            Players = new PlayerRepository(),
            LevelCalc = levelCalc,
            ModLog = new ModifierLog(null),
            PrimNick = "IdleBot",
        };

        var messenger = new ChannelMessenger(_bot, config, _state.ModLog, _state);
        _channelTracker = new ChannelTracker();
        var questEngine = new QuestEngine(_state, config, messenger, []);
        _handler = new NickChangeHandler(_state, _bot, questEngine, penaltyCalc, _channelTracker);
    }

    private static IUser MakeUser(string nick, string hostmask)
    {
        var user = Substitute.For<IUser>();
        user.Nick.Returns(nick);
        user.Hostmask.Returns(hostmask);
        return user;
    }

    [Fact]
    public async Task UpdatesNickAndPenalizes()
    {
        _state.Players.Add(new Player
        {
            Name = "Hero", Nick = "OldNick", Online = true,
            UserHost = "OldNick!u@host", Level = 5, Next = 5000,
        });
        _channelTracker.TrackJoin("OldNick", _testClock.Now - 100);

        var evt = new NickChangedEvent
        {
            RawMessage = new IrcMessage("NICK", []),
            User = MakeUser("NewNick", "NewNick!u@host"),
            OldNick = "OldNick", NewNick = "NewNick",
        };
        await _handler.Handle(evt, CancellationToken.None);

        Assert.Equal("NewNick", _state.Players["Hero"]!.Nick);
        Assert.True(_state.Players["Hero"]!.Next > 5000);
        Assert.True(_channelTracker.IsOnChannel("NewNick"));
        Assert.False(_channelTracker.IsOnChannel("OldNick"));
    }
}

public class KickHandlerTests
{
    private readonly IBot _bot;
    private readonly GameState _state;
    private readonly TestGameClock _testClock;
    private readonly ChannelTracker _channelTracker;
    private readonly KickHandler _handler;

    public KickHandlerTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var config = new IdleRpgConfig { BotChan = "#test", RpBase = 600 };
        var levelCalc = new LevelCalculator(config.RpBase, config.RpStep, config.RpPenStep);
        var penaltyCalc = new PenaltyCalculator(levelCalc, config.RpBase, config.LimitPen);

        _testClock = new TestGameClock();
        _state = new GameState
        {
            Clock = _testClock,
            Players = new PlayerRepository(),
            LevelCalc = levelCalc,
            ModLog = new ModifierLog(null),
            PrimNick = "IdleBot",
        };

        var messenger = new ChannelMessenger(_bot, config, _state.ModLog, _state);
        _channelTracker = new ChannelTracker();
        var questEngine = new QuestEngine(_state, config, messenger, []);
        _handler = new KickHandler(_state, questEngine, penaltyCalc, _bot, _channelTracker);
    }

    private static IUser MakeUser(string nick, string hostmask)
    {
        var user = Substitute.For<IUser>();
        user.Nick.Returns(nick);
        user.Hostmask.Returns(hostmask);
        return user;
    }

    private static IChannel MakeChannel(string name)
    {
        var chan = Substitute.For<IChannel>();
        chan.Name.Returns(name);
        return chan;
    }

    [Fact]
    public async Task AppliesPenalty()
    {
        _state.Players.Add(new Player
        {
            Name = "Hero", Nick = "HeroNick", Online = true, Level = 5, Next = 5000,
        });
        _channelTracker.TrackJoin("HeroNick", _testClock.Now - 100);

        var evt = new UserKickedEvent
        {
            RawMessage = new IrcMessage("KICK", []),
            Kicker = MakeUser("Admin", "Admin!a@host"),
            Kicked = MakeUser("HeroNick", "HeroNick!u@host"),
            Channel = MakeChannel("#test"),
        };
        await _handler.Handle(evt, CancellationToken.None);

        Assert.True(_state.Players["Hero"]!.Next > 5000);
        Assert.False(_channelTracker.IsOnChannel("HeroNick"));
    }
}
