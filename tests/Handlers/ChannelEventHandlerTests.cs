using Marv.Core.Events;
using Marv.Core.Platform;
using Marv.Core.Protocol;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Handlers;
using Marv.Plugins.IdleRpg.Models;
using NSubstitute;
using Xunit;

namespace Marv.Plugins.IdleRpg.Tests.Handlers;

public class ChannelEventHandlerTests
{
    private readonly IBot _bot;
    private readonly IdleRpgConfig _config;
    private readonly GameState _state;
    private readonly ChannelEventHandlers _handler;

    public ChannelEventHandlerTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        _config = new IdleRpgConfig
        {
            BotChan = "#test",
            RpBase = 600,
            DetectSplits = true,
            SplitWait = 900,
            VoiceOnLogin = true,
            AutoLogin = true,
        };
        var levelCalc = new LevelCalculator(_config.RpBase, _config.RpStep, _config.RpPenStep);
        var penaltyEngine = new PenaltyEngine(levelCalc, _config.RpBase, _config.LimitPen);
        var itemEngine = new ItemEngine("IdleBot");

        _state = new GameState
        {
            LevelCalc = levelCalc,
            PenaltyEngine = penaltyEngine,
            ItemEngine = itemEngine,
            ModLog = new ModifierLog(null),
            PrimNick = "IdleBot",
        };

        var questEngine = new QuestEngine(_state, _config, _bot);
        _handler = new ChannelEventHandlers(_state, _config, _bot, questEngine);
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
    public async Task HandleJoin_AddsToOnChan()
    {
        var evt = new UserJoinedEvent
        {
            RawMessage = new IrcMessage("JOIN", []),
            User = MakeUser("NewUser", "NewUser!u@host"),
            Channel = MakeChannel("#test"),
        };

        await _handler.HandleJoin(evt, CancellationToken.None);

        Assert.True(_state.OnChan.ContainsKey("NewUser"));
    }

    [Fact]
    public async Task HandleJoin_NetsplitRejoin_RestoresPlayer()
    {
        _state.Players["Hero"] = new Player
        {
            Name = "Hero", Nick = "OldNick", Online = false,
            UserHost = "OldNick!u@split.host", Level = 10, Class = "Warrior",
        };
        _state.Splits["OldNick!u@split.host"] = (GameState.Now() - 10, "Hero");

        var evt = new UserJoinedEvent
        {
            RawMessage = new IrcMessage("JOIN", []),
            User = MakeUser("Hero", "OldNick!u@split.host"),
            Channel = MakeChannel("#test"),
        };

        await _handler.HandleJoin(evt, CancellationToken.None);

        Assert.True(_state.Players["Hero"].Online);
        Assert.Empty(_state.Splits);
        await _bot.Received(1).GiveVoiceAsync("#test", "Hero", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleJoin_AutoLogin_MatchesByHostmask()
    {
        _state.Players["Hero"] = new Player
        {
            Name = "Hero", Nick = "OldNick", Online = false,
            UserHost = "NewNick!u@my.host", Level = 5, Class = "Mage",
            Next = 5000,
        };

        var evt = new UserJoinedEvent
        {
            RawMessage = new IrcMessage("JOIN", []),
            User = MakeUser("NewNick", "NewNick!u@my.host"),
            Channel = MakeChannel("#test"),
        };

        await _handler.HandleJoin(evt, CancellationToken.None);

        Assert.True(_state.Players["Hero"].Online);
        Assert.Equal("NewNick", _state.Players["Hero"].Nick);
        await _bot.Received(1).GiveVoiceAsync("#test", "NewNick", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleQuit_AppliesPenalty()
    {
        _state.Players["Hero"] = new Player
        {
            Name = "Hero", Nick = "HeroNick", Online = true,
            Level = 5, Next = 5000,
        };
        _state.OnChan["HeroNick"] = GameState.Now() - 100;

        var evt = new UserQuitEvent
        {
            RawMessage = new IrcMessage("QUIT", []),
            User = MakeUser("HeroNick", "HeroNick!u@host"),
            Reason = "Client Quit",
            AffectedChannels = [],
        };

        await _handler.HandleQuit(evt, CancellationToken.None);

        Assert.True(_state.Players["Hero"].Next > 5000);
        Assert.False(_state.OnChan.ContainsKey("HeroNick"));
    }

    [Fact]
    public async Task HandleQuit_NetsplitDetected_DoesNotPenalize()
    {
        _state.Players["Hero"] = new Player
        {
            Name = "Hero", Nick = "HeroNick", Online = true,
            UserHost = "HeroNick!u@host", Level = 5, Next = 5000,
        };
        _state.OnChan["HeroNick"] = GameState.Now() - 100;

        var evt = new UserQuitEvent
        {
            RawMessage = new IrcMessage("QUIT", []),
            User = MakeUser("HeroNick", "HeroNick!u@host"),
            Reason = "irc.server.one irc.server.two",
            AffectedChannels = [],
        };

        await _handler.HandleQuit(evt, CancellationToken.None);

        Assert.Equal(5000, _state.Players["Hero"].Next);
        Assert.True(_state.Splits.ContainsKey("HeroNick!u@host"));
    }

    [Fact]
    public async Task HandlePart_AppliesPenaltyAndNotifies()
    {
        _state.Players["Hero"] = new Player
        {
            Name = "Hero", Nick = "HeroNick", Online = true,
            Level = 5, Next = 5000,
        };
        _state.OnChan["HeroNick"] = GameState.Now() - 100;

        var evt = new UserPartedEvent
        {
            RawMessage = new IrcMessage("PART", []),
            User = MakeUser("HeroNick", "HeroNick!u@host"),
            Channel = MakeChannel("#test"),
        };

        await _handler.HandlePart(evt, CancellationToken.None);

        Assert.True(_state.Players["Hero"].Next > 5000);
        Assert.False(_state.OnChan.ContainsKey("HeroNick"));
        await _bot.Received(1).SendNoticeAsync("HeroNick", Arg.Is<string>(s => s.Contains("Penalty")), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleNickChange_UpdatesNickAndPenalizes()
    {
        _state.Players["Hero"] = new Player
        {
            Name = "Hero", Nick = "OldNick", Online = true,
            UserHost = "OldNick!u@host", Level = 5, Next = 5000,
        };
        _state.OnChan["OldNick"] = GameState.Now() - 100;

        var evt = new NickChangedEvent
        {
            RawMessage = new IrcMessage("NICK", []),
            User = MakeUser("NewNick", "NewNick!u@host"),
            OldNick = "OldNick",
            NewNick = "NewNick",
        };

        await _handler.HandleNickChange(evt, CancellationToken.None);

        Assert.Equal("NewNick", _state.Players["Hero"].Nick);
        Assert.True(_state.Players["Hero"].Next > 5000);
        Assert.True(_state.OnChan.ContainsKey("NewNick"));
        Assert.False(_state.OnChan.ContainsKey("OldNick"));
    }

    [Fact]
    public async Task HandleKick_AppliesPenalty()
    {
        _state.Players["Hero"] = new Player
        {
            Name = "Hero", Nick = "HeroNick", Online = true,
            Level = 5, Next = 5000,
        };
        _state.OnChan["HeroNick"] = GameState.Now() - 100;

        var evt = new UserKickedEvent
        {
            RawMessage = new IrcMessage("KICK", []),
            Kicker = MakeUser("Admin", "Admin!a@host"),
            Kicked = MakeUser("HeroNick", "HeroNick!u@host"),
            Channel = MakeChannel("#test"),
        };

        await _handler.HandleKick(evt, CancellationToken.None);

        Assert.True(_state.Players["Hero"].Next > 5000);
        Assert.False(_state.OnChan.ContainsKey("HeroNick"));
    }

    [Fact]
    public void CheckSplits_ExpiresOldSplits()
    {
        _state.Players["Hero"] = new Player
        {
            Name = "Hero", Nick = "HeroNick", Online = true,
            Level = 5, Next = 5000,
        };
        _state.Splits["HeroNick!u@host"] = (GameState.Now() - 1000, "Hero");

        _handler.CheckSplits();

        Assert.Empty(_state.Splits);
        Assert.True(_state.Players["Hero"].Next > 5000);
    }
}
