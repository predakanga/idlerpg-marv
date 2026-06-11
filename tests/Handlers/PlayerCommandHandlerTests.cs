using Marv.Core.Platform;
using Marv.Core.Plugin;
using Marv.Core.Protocol;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Handlers;
using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Security;
using Marv.Plugins.IdleRpg.Services;
using Marv.Plugins.IdleRpg.Tests.Services;
using NSubstitute;
using Xunit;

namespace Marv.Plugins.IdleRpg.Tests.Handlers;

public class PlayerCommandHandlerTests
{
    private readonly IBot _bot;
    private readonly IdleRpgConfig _config;
    private readonly GameState _state;
    private readonly ChannelTracker _channelTracker;
    private readonly PlayerCommandHandlers _handlers;

    public PlayerCommandHandlerTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var stats = Substitute.For<IBotStatistics>();
        stats.Uptime.Returns(TimeSpan.FromSeconds(3661));
        stats.BytesSent.Returns(12345L);
        stats.BytesReceived.Returns(67890L);
        _bot.Statistics.Returns(stats);
        _bot.OutboundQueueCount.Returns(5);

        _config = new IdleRpgConfig { BotChan = "#test" };
        var levelCalc = new LevelCalculator(_config.RpBase, _config.RpStep, _config.RpPenStep);
        var penaltyEngine = new PenaltyEngine(levelCalc, _config.RpBase, _config.LimitPen);
        var itemEngine = new ItemEngine("IdleBot");

        _state = new GameState
        {
            Clock = new TestGameClock(),
            LevelCalc = levelCalc,
            PenaltyEngine = penaltyEngine,
            ItemEngine = itemEngine,
            ModLog = new ModifierLog(null),
            PrimNick = "IdleBot",
        };

        var messenger = new ChannelMessenger(_bot, _config, _state.ModLog, _state);
        _channelTracker = new ChannelTracker();
        var questEngine = new QuestEngine(_state, _config, messenger);
        _handlers = new PlayerCommandHandlers(_state, _config, _bot, questEngine, new PasswordService(), messenger, _channelTracker);
    }

    private CommandContext MakeCtx(string command, params string[] args)
    {
        var sender = Substitute.For<IUser>();
        sender.Nick.Returns("TestNick");
        sender.Hostmask.Returns("TestNick!user@host.com");

        return new CommandContext
        {
            Command = command,
            ArgString = string.Join(" ", args),
            Args = args.ToList(),
            Channel = null,
            Sender = sender,
            Bot = _bot,
            RawMessage = new IrcMessage("PRIVMSG", []),
        };
    }

    [Fact]
    public async Task Register_TooFewArgs_ShowsUsage()
    {
        var ctx = MakeCtx("register", "Poseidon", "pass");
        await _handlers.HandleRegister(ctx, CancellationToken.None);

        await _bot.Received().SendMessageAsync("TestNick",
            "Try: REGISTER <char name> <password> <class>", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Register_NameTooLong_Rejects()
    {
        _channelTracker.TrackJoin("TestNick", 0);
        var ctx = MakeCtx("register", "VeryLongCharacterName", "pass", "Warrior");
        await _handlers.HandleRegister(ctx, CancellationToken.None);

        await _bot.Received().SendMessageAsync("TestNick",
            "Sorry, character names must be < 17 and > 0 chars long.", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Register_NotInChannel_Rejects()
    {
        var ctx = MakeCtx("register", "Hero", "pass", "Fighter");
        await _handlers.HandleRegister(ctx, CancellationToken.None);

        await _bot.Received().SendMessageAsync("TestNick",
            "Sorry, you're not in #test.", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Register_Success_CreatesPlayer()
    {
        _channelTracker.TrackJoin("TestNick", 0);
        var ctx = MakeCtx("register", "Hero", "pass", "God", "of", "War");
        await _handlers.HandleRegister(ctx, CancellationToken.None);

        Assert.True(_state.Players.ContainsKey("Hero"));
        var player = _state.Players["Hero"];
        Assert.Equal("God of War", player.Class);
        Assert.Equal("TestNick", player.Nick);
        Assert.True(player.Online);
        Assert.Equal(0, player.Level);
        Assert.Equal(_config.RpBase, player.Next);
    }

    [Fact]
    public async Task Register_DuplicateName_Rejects()
    {
        _channelTracker.TrackJoin("TestNick", 0);
        _state.Players["Hero"] = new Player { Name = "Hero" };

        var ctx = MakeCtx("register", "Hero", "pass", "Fighter");
        await _handlers.HandleRegister(ctx, CancellationToken.None);

        await _bot.Received().SendMessageAsync("TestNick",
            "Sorry, that character name is already in use.", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Register_BotName_Rejects()
    {
        _channelTracker.TrackJoin("TestNick", 0);
        var ctx = MakeCtx("register", "IdleBot", "pass", "Bot");
        await _handlers.HandleRegister(ctx, CancellationToken.None);

        await _bot.Received().SendMessageAsync("TestNick",
            "Sorry, that character name cannot be registered.", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Login_Success_SetsOnline()
    {
        _channelTracker.TrackJoin("TestNick", 0);
        _state.Players["Hero"] = new Player
        {
            Name = "Hero",
            Pass = DESCrypt.Crypt("secret", "ab"),
            Level = 5,
            Class = "Warrior",
            Next = 1000,
        };

        var ctx = MakeCtx("login", "Hero", "secret");
        await _handlers.HandleLogin(ctx, CancellationToken.None);

        Assert.True(_state.Players["Hero"].Online);
        Assert.Equal("TestNick", _state.Players["Hero"].Nick);

        await _bot.Received().SendNoticeAsync("TestNick",
            Arg.Is<string>(s => s.StartsWith("Logon successful.")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Login_WrongPassword_Rejects()
    {
        _channelTracker.TrackJoin("TestNick", 0);
        _state.Players["Hero"] = new Player
        {
            Name = "Hero",
            Pass = DESCrypt.Crypt("secret", "ab"),
        };

        var ctx = MakeCtx("login", "Hero", "wrongpass");
        await _handlers.HandleLogin(ctx, CancellationToken.None);

        await _bot.Received().SendNoticeAsync("TestNick",
            "Wrong password.", Arg.Any<CancellationToken>());
        Assert.False(_state.Players["Hero"].Online);
    }

    [Fact]
    public async Task Login_NoSuchAccount_Rejects()
    {
        var ctx = MakeCtx("login", "Nobody", "pass");
        await _handlers.HandleLogin(ctx, CancellationToken.None);

        await _bot.Received().SendNoticeAsync("TestNick",
            "Sorry, no such account name. Note that account names are case sensitive.",
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Logout_LoggedIn_AppliesPenalty()
    {
        _state.Players["Hero"] = new Player { Name = "Hero", Nick = "TestNick", Online = true, Next = 500 };

        var ctx = MakeCtx("logout");
        await _handlers.HandleLogout(ctx, CancellationToken.None);

        Assert.False(_state.Players["Hero"].Online);
        Assert.True(_state.Players["Hero"].Next > 500);
    }

    [Fact]
    public async Task Logout_NotLoggedIn_ShowsError()
    {
        var ctx = MakeCtx("logout");
        await _handlers.HandleLogout(ctx, CancellationToken.None);

        await _bot.Received().SendMessageAsync("TestNick",
            "You are not logged in.", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Whoami_LoggedIn_ShowsInfo()
    {
        _state.Players["Hero"] = new Player
        {
            Name = "Hero", Nick = "TestNick", Online = true,
            Level = 3, Class = "Warrior", Next = 1234
        };

        var ctx = MakeCtx("whoami");
        await _handlers.HandleWhoami(ctx, CancellationToken.None);

        await _bot.Received().SendMessageAsync("TestNick",
            Arg.Is<string>(s => s.Contains("Hero") && s.Contains("level 3") && s.Contains("Warrior")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Newpass_ChangesPassword()
    {
        _state.Players["Hero"] = new Player { Name = "Hero", Nick = "TestNick", Online = true, Pass = "old" };

        var ctx = MakeCtx("newpass", "newpass123");
        await _handlers.HandleNewpass(ctx, CancellationToken.None);

        Assert.NotEqual("old", _state.Players["Hero"].Pass);
        await _bot.Received().SendMessageAsync("TestNick",
            "Your password was changed.", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Align_ChangesAlignment()
    {
        _state.Players["Hero"] = new Player { Name = "Hero", Nick = "TestNick", Online = true };

        var ctx = MakeCtx("align", "evil");
        await _handlers.HandleAlign(ctx, CancellationToken.None);

        Assert.Equal(Alignment.Evil, _state.Players["Hero"].Alignment);
    }

    [Fact]
    public async Task Removeme_DeletesAccount()
    {
        _state.Players["Hero"] = new Player { Name = "Hero", Nick = "TestNick", Online = true, Class = "Warrior" };

        var ctx = MakeCtx("removeme");
        await _handlers.HandleRemoveme(ctx, CancellationToken.None);

        Assert.False(_state.Players.ContainsKey("Hero"));
    }

    [Fact]
    public async Task Quest_NoActiveQuest_ShowsMessage()
    {
        var ctx = MakeCtx("quest");
        await _handlers.HandleQuest(ctx, CancellationToken.None);

        await _bot.Received().SendMessageAsync("TestNick",
            "There is no active quest.", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Help_NonAdmin_ShowsUrl()
    {
        var ctx = MakeCtx("help");
        await _handlers.HandleHelp(ctx, CancellationToken.None);

        await _bot.Received().SendMessageAsync("TestNick",
            Arg.Is<string>(s => s.Contains(_config.HelpUrl)),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Info_Admin_IncludesStatsFields()
    {
        _state.Players["AdminChar"] = new Player
        {
            Name = "AdminChar", Nick = "TestNick", Online = true, IsAdmin = true
        };

        var ctx = MakeCtx("info");
        await _handlers.HandleInfo(ctx, CancellationToken.None);

        await _bot.Received().SendMessageAsync("TestNick",
            Arg.Is<string>(s =>
                s.Contains("Outgoing queue: 5") &&
                s.Contains("Bytes sent/received: 12345/67890") &&
                s.Contains("Uptime:")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Info_NonAdmin_WithAllowUserInfo_NoStats()
    {
        var ctx = MakeCtx("info");
        await _handlers.HandleInfo(ctx, CancellationToken.None);

        await _bot.Received().SendMessageAsync("TestNick",
            Arg.Is<string>(s => s.Contains("IRPG bot v3.3") && !s.Contains("Outgoing queue")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public void HashPassword_VerifyPassword_RoundTrips()
    {
        var passwords = new PasswordService();
        var hash = passwords.HashPassword("test123");
        Assert.True(passwords.VerifyPassword("test123", hash));
        Assert.False(passwords.VerifyPassword("wrong", hash));
    }

    [Fact]
    public void VerifyPassword_UnixCrypt_Works()
    {
        var passwords = new PasswordService();
        var hash = DESCrypt.Crypt("secret", "ab");
        Assert.True(passwords.VerifyPassword("secret", hash));
        Assert.False(passwords.VerifyPassword("wrong", hash));
    }
}
