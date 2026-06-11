using Marv.Core.Events;
using Marv.Core.Platform;
using Marv.Core.Protocol;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Handlers;
using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Services;
using Marv.Plugins.IdleRpg.Tests.Services;
using NSubstitute;
using Xunit;

namespace Marv.Plugins.IdleRpg.Tests.Handlers;

public class MessagePenaltyHandlerTests
{
    private readonly IBot _bot;
    private readonly IdleRpgConfig _config;
    private readonly GameState _state;
    private readonly TestGameClock _testClock;
    private readonly ChannelTracker _channelTracker;
    private readonly MessagePenaltyHandler _handler;

    public MessagePenaltyHandlerTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        _config = new IdleRpgConfig
        {
            BotChan = "#test",
            RpBase = 600,
            AdvertBan = true,
        };
        var levelCalc = new LevelCalculator(_config.RpBase, _config.RpStep, _config.RpPenStep);
        var penaltyEngine = new PenaltyEngine(levelCalc, _config.RpBase, _config.LimitPen);
        var itemEngine = new ItemEngine("IdleBot");

        _testClock = new TestGameClock();
        _state = new GameState
        {
            Clock = _testClock,
            LevelCalc = levelCalc,
            PenaltyEngine = penaltyEngine,
            ItemEngine = itemEngine,
            ModLog = new ModifierLog(null),
            PrimNick = "IdleBot",
        };

        _channelTracker = new ChannelTracker();
        _handler = new MessagePenaltyHandler(_state, _config, _bot, _channelTracker);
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
    public async Task HandleChannelMessage_AppliesPenaltyToOnlinePlayer()
    {
        _state.Players["Hero"] = new Player
        {
            Name = "Hero", Nick = "HeroNick", Online = true,
            Level = 5, Next = 5000,
        };

        var evt = new MessageEvent
        {
            RawMessage = new IrcMessage("PRIVMSG", []),
            Sender = MakeUser("HeroNick", "HeroNick!u@host"),
            Channel = MakeChannel("#test"),
            Text = "hello everyone",
        };

        await _handler.HandleChannelMessage(evt, CancellationToken.None);

        Assert.True(_state.Players["Hero"].Next > 5000);
        await _bot.Received(1).SendNoticeAsync("HeroNick", Arg.Is<string>(s => s.Contains("Penalty")), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleChannelMessage_IgnoresDirectMessages()
    {
        _state.Players["Hero"] = new Player
        {
            Name = "Hero", Nick = "HeroNick", Online = true,
            Level = 5, Next = 5000,
        };

        var evt = new MessageEvent
        {
            RawMessage = new IrcMessage("PRIVMSG", []),
            Sender = MakeUser("HeroNick", "HeroNick!u@host"),
            Channel = null,
            Text = "hello",
        };

        await _handler.HandleChannelMessage(evt, CancellationToken.None);

        Assert.Equal(5000, _state.Players["Hero"].Next);
    }

    [Fact]
    public async Task HandleChannelMessage_AdvertBan_KicksAndBansUrl()
    {
        _channelTracker.TrackJoin("Spammer", _testClock.Now - 10); // joined 10 seconds ago

        var evt = new MessageEvent
        {
            RawMessage = new IrcMessage("PRIVMSG", []),
            Sender = MakeUser("Spammer", "Spammer!u@spam.host"),
            Channel = MakeChannel("#test"),
            Text = "check out http://spam.example.com",
        };

        await _handler.HandleChannelMessage(evt, CancellationToken.None);

        await _bot.Received(1).KickAsync("#test", "Spammer", "No advertising.", Arg.Any<CancellationToken>());
        await _bot.Received(1).SetModeAsync("#test", "+b", "*!*@spam.host", Arg.Any<CancellationToken>());
        Assert.Contains("*!*@spam.host", _channelTracker.DrainBans());
    }

    [Fact]
    public async Task HandleChannelMessage_AdvertBan_IgnoresOldJoiners()
    {
        _state.Players["Regular"] = new Player
        {
            Name = "Regular", Nick = "RegularNick", Online = true,
            Level = 5, Next = 5000,
        };
        _channelTracker.TrackJoin("RegularNick", _testClock.Now - 200); // joined 200 seconds ago

        var evt = new MessageEvent
        {
            RawMessage = new IrcMessage("PRIVMSG", []),
            Sender = MakeUser("RegularNick", "RegularNick!u@host"),
            Channel = MakeChannel("#test"),
            Text = "look at http://example.com",
        };

        await _handler.HandleChannelMessage(evt, CancellationToken.None);

        await _bot.DidNotReceive().KickAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
        Assert.True(_state.Players["Regular"].Next > 5000);
    }

    [Fact]
    public async Task HandleChannelNotice_AppliesPenalty()
    {
        _state.Players["Hero"] = new Player
        {
            Name = "Hero", Nick = "HeroNick", Online = true,
            Level = 5, Next = 5000,
        };

        var evt = new NoticeEvent
        {
            RawMessage = new IrcMessage("NOTICE", []),
            Sender = MakeUser("HeroNick", "HeroNick!u@host"),
            Channel = MakeChannel("#test"),
            Text = "some notice",
        };

        await _handler.HandleChannelNotice(evt, CancellationToken.None);

        Assert.True(_state.Players["Hero"].Next > 5000);
    }
}
