using Marv.Core.Platform;
using Marv.Core.Plugin;
using Marv.Core.Protocol;
using Marv.Plugins.IdleRpg.Commands;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Security;
using Marv.Plugins.IdleRpg.Services;
using Marv.Plugins.IdleRpg.Tests.Services;
using NSubstitute;
using Xunit;

namespace Marv.Plugins.IdleRpg.Tests.Commands;

public class LogoutCommandTests
{
    private readonly IBot _bot;
    private readonly GameState _state;
    private readonly LogoutCommand _command;

    public LogoutCommandTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var config = new IdleRpgConfig { BotChan = "#test" };
        var levelCalc = new LevelCalculator(config.RpBase, config.RpStep, config.RpPenStep);
        var penaltyCalc = new PenaltyCalculator(levelCalc, config.RpBase, config.LimitPen);

        _state = new GameState
        {
            Clock = new TestGameClock(),
            Players = new PlayerRepository(),
            LevelCalc = levelCalc,
            ModLog = new ModifierLog(null),
            PrimNick = "IdleBot",
        };

        var messenger = new ChannelMessenger(_bot, config, _state.ModLog, _state);
        var questEngine = new QuestEngine(_state, config, messenger, []);
        _command = new LogoutCommand(_state, questEngine, penaltyCalc, messenger);
    }

    private CommandContext MakeCtx()
    {
        var sender = Substitute.For<IUser>();
        sender.Nick.Returns("TestNick");
        sender.Hostmask.Returns("TestNick!user@host.com");
        return new CommandContext
        {
            Command = "logout", ArgString = "", Args = [],
            Channel = null, Sender = sender, Bot = _bot,
            RawMessage = new IrcMessage("PRIVMSG", []),
        };
    }

    [Fact]
    public async Task LoggedIn_AppliesPenalty()
    {
        _state.Players.Add(new Player { Name = "Hero", Nick = "TestNick", Online = true, Next = 500 });
        await _command.Execute(MakeCtx(), CancellationToken.None);

        Assert.False(_state.Players["Hero"]!.Online);
        Assert.True(_state.Players["Hero"]!.Next > 500);
    }

    [Fact]
    public async Task NotLoggedIn_ShowsError()
    {
        await _command.Execute(MakeCtx(), CancellationToken.None);

        await _bot.Received().SendMessageAsync("TestNick",
            "You are not logged in.", Arg.Any<CancellationToken>());
    }
}

public class WhoamiCommandTests
{
    private readonly IBot _bot;
    private readonly GameState _state;
    private readonly WhoamiCommand _command;

    public WhoamiCommandTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var config = new IdleRpgConfig { BotChan = "#test" };
        var levelCalc = new LevelCalculator(config.RpBase, config.RpStep, config.RpPenStep);

        _state = new GameState
        {
            Clock = new TestGameClock(),
            Players = new PlayerRepository(),
            LevelCalc = levelCalc,
            ModLog = new ModifierLog(null),
            PrimNick = "IdleBot",
        };

        var messenger = new ChannelMessenger(_bot, config, _state.ModLog, _state);
        _command = new WhoamiCommand(_state, messenger);
    }

    private CommandContext MakeCtx()
    {
        var sender = Substitute.For<IUser>();
        sender.Nick.Returns("TestNick");
        sender.Hostmask.Returns("TestNick!user@host.com");
        return new CommandContext
        {
            Command = "whoami", ArgString = "", Args = [],
            Channel = null, Sender = sender, Bot = _bot,
            RawMessage = new IrcMessage("PRIVMSG", []),
        };
    }

    [Fact]
    public async Task LoggedIn_ShowsInfo()
    {
        _state.Players.Add(new Player
        {
            Name = "Hero", Nick = "TestNick", Online = true,
            Level = 3, Class = "Warrior", Next = 1234
        });
        await _command.Execute(MakeCtx(), CancellationToken.None);

        await _bot.Received().SendMessageAsync("TestNick",
            Arg.Is<string>(s => s.Contains("Hero") && s.Contains("level 3") && s.Contains("Warrior")),
            Arg.Any<CancellationToken>());
    }
}

public class NewpassCommandTests
{
    private readonly IBot _bot;
    private readonly GameState _state;
    private readonly NewpassCommand _command;

    public NewpassCommandTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var config = new IdleRpgConfig { BotChan = "#test" };
        var levelCalc = new LevelCalculator(config.RpBase, config.RpStep, config.RpPenStep);

        _state = new GameState
        {
            Clock = new TestGameClock(),
            Players = new PlayerRepository(),
            LevelCalc = levelCalc,
            ModLog = new ModifierLog(null),
            PrimNick = "IdleBot",
        };

        var messenger = new ChannelMessenger(_bot, config, _state.ModLog, _state);
        _command = new NewpassCommand(_state, new PasswordService(), messenger);
    }

    private CommandContext MakeCtx(params string[] args)
    {
        var sender = Substitute.For<IUser>();
        sender.Nick.Returns("TestNick");
        sender.Hostmask.Returns("TestNick!user@host.com");
        return new CommandContext
        {
            Command = "newpass", ArgString = string.Join(" ", args), Args = args.ToList(),
            Channel = null, Sender = sender, Bot = _bot,
            RawMessage = new IrcMessage("PRIVMSG", []),
        };
    }

    [Fact]
    public async Task ChangesPassword()
    {
        _state.Players.Add(new Player { Name = "Hero", Nick = "TestNick", Online = true, Pass = "old" });
        await _command.Execute(MakeCtx("newpass123"), CancellationToken.None);

        Assert.NotEqual("old", _state.Players["Hero"]!.Pass);
        await _bot.Received().SendMessageAsync("TestNick",
            "Your password was changed.", Arg.Any<CancellationToken>());
    }
}

public class AlignCommandTests
{
    private readonly IBot _bot;
    private readonly GameState _state;
    private readonly AlignCommand _command;

    public AlignCommandTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var config = new IdleRpgConfig { BotChan = "#test" };
        var levelCalc = new LevelCalculator(config.RpBase, config.RpStep, config.RpPenStep);

        _state = new GameState
        {
            Clock = new TestGameClock(),
            Players = new PlayerRepository(),
            LevelCalc = levelCalc,
            ModLog = new ModifierLog(null),
            PrimNick = "IdleBot",
        };

        var messenger = new ChannelMessenger(_bot, config, _state.ModLog, _state);
        _command = new AlignCommand(_state, messenger);
    }

    private CommandContext MakeCtx(params string[] args)
    {
        var sender = Substitute.For<IUser>();
        sender.Nick.Returns("TestNick");
        sender.Hostmask.Returns("TestNick!user@host.com");
        return new CommandContext
        {
            Command = "align", ArgString = string.Join(" ", args), Args = args.ToList(),
            Channel = null, Sender = sender, Bot = _bot,
            RawMessage = new IrcMessage("PRIVMSG", []),
        };
    }

    [Fact]
    public async Task ChangesAlignment()
    {
        _state.Players.Add(new Player { Name = "Hero", Nick = "TestNick", Online = true });
        await _command.Execute(MakeCtx("evil"), CancellationToken.None);

        Assert.Equal(Alignment.Evil, _state.Players["Hero"]!.Alignment);
    }
}

public class RemovemeCommandTests
{
    private readonly IBot _bot;
    private readonly GameState _state;
    private readonly RemovemeCommand _command;

    public RemovemeCommandTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var config = new IdleRpgConfig { BotChan = "#test" };
        var levelCalc = new LevelCalculator(config.RpBase, config.RpStep, config.RpPenStep);

        _state = new GameState
        {
            Clock = new TestGameClock(),
            Players = new PlayerRepository(),
            LevelCalc = levelCalc,
            ModLog = new ModifierLog(null),
            PrimNick = "IdleBot",
        };

        var messenger = new ChannelMessenger(_bot, config, _state.ModLog, _state);
        _command = new RemovemeCommand(_state, messenger);
    }

    private CommandContext MakeCtx()
    {
        var sender = Substitute.For<IUser>();
        sender.Nick.Returns("TestNick");
        sender.Hostmask.Returns("TestNick!user@host.com");
        return new CommandContext
        {
            Command = "removeme", ArgString = "", Args = [],
            Channel = null, Sender = sender, Bot = _bot,
            RawMessage = new IrcMessage("PRIVMSG", []),
        };
    }

    [Fact]
    public async Task DeletesAccount()
    {
        _state.Players.Add(new Player { Name = "Hero", Nick = "TestNick", Online = true, Class = "Warrior" });
        await _command.Execute(MakeCtx(), CancellationToken.None);

        Assert.Null(_state.Players["Hero"]);
    }
}

public class QuestCommandTests
{
    private readonly IBot _bot;
    private readonly QuestCommand _command;

    public QuestCommandTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var config = new IdleRpgConfig { BotChan = "#test" };
        var levelCalc = new LevelCalculator(config.RpBase, config.RpStep, config.RpPenStep);

        var state = new GameState
        {
            Clock = new TestGameClock(),
            Players = new PlayerRepository(),
            LevelCalc = levelCalc,
            ModLog = new ModifierLog(null),
            PrimNick = "IdleBot",
        };

        var messenger = new ChannelMessenger(_bot, config, state.ModLog, state);
        _command = new QuestCommand(state, config, messenger);
    }

    private CommandContext MakeCtx()
    {
        var sender = Substitute.For<IUser>();
        sender.Nick.Returns("TestNick");
        sender.Hostmask.Returns("TestNick!user@host.com");
        return new CommandContext
        {
            Command = "quest", ArgString = "", Args = [],
            Channel = null, Sender = sender, Bot = _bot,
            RawMessage = new IrcMessage("PRIVMSG", []),
        };
    }

    [Fact]
    public async Task NoActiveQuest_ShowsMessage()
    {
        await _command.Execute(MakeCtx(), CancellationToken.None);

        await _bot.Received().SendMessageAsync("TestNick",
            "There is no active quest.", Arg.Any<CancellationToken>());
    }
}

public class HelpCommandTests
{
    private readonly IBot _bot;
    private readonly IdleRpgConfig _config;
    private readonly HelpCommand _command;

    public HelpCommandTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        _config = new IdleRpgConfig { BotChan = "#test" };
        var levelCalc = new LevelCalculator(_config.RpBase, _config.RpStep, _config.RpPenStep);

        var state = new GameState
        {
            Clock = new TestGameClock(),
            Players = new PlayerRepository(),
            LevelCalc = levelCalc,
            ModLog = new ModifierLog(null),
            PrimNick = "IdleBot",
        };

        var messenger = new ChannelMessenger(_bot, _config, state.ModLog, state);
        _command = new HelpCommand(state, _config, messenger);
    }

    private CommandContext MakeCtx()
    {
        var sender = Substitute.For<IUser>();
        sender.Nick.Returns("TestNick");
        sender.Hostmask.Returns("TestNick!user@host.com");
        return new CommandContext
        {
            Command = "help", ArgString = "", Args = [],
            Channel = null, Sender = sender, Bot = _bot,
            RawMessage = new IrcMessage("PRIVMSG", []),
        };
    }

    [Fact]
    public async Task NonAdmin_ShowsUrl()
    {
        await _command.Execute(MakeCtx(), CancellationToken.None);

        await _bot.Received().SendMessageAsync("TestNick",
            Arg.Is<string>(s => s.Contains(_config.HelpUrl)),
            Arg.Any<CancellationToken>());
    }
}

public class InfoCommandTests
{
    private readonly IBot _bot;
    private readonly GameState _state;
    private readonly InfoCommand _command;

    public InfoCommandTests()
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

        var config = new IdleRpgConfig { BotChan = "#test" };
        var levelCalc = new LevelCalculator(config.RpBase, config.RpStep, config.RpPenStep);

        _state = new GameState
        {
            Clock = new TestGameClock(),
            Players = new PlayerRepository(),
            LevelCalc = levelCalc,
            ModLog = new ModifierLog(null),
            PrimNick = "IdleBot",
        };

        var messenger = new ChannelMessenger(_bot, config, _state.ModLog, _state);
        _command = new InfoCommand(_state, config, _bot, messenger);
    }

    private CommandContext MakeCtx()
    {
        var sender = Substitute.For<IUser>();
        sender.Nick.Returns("TestNick");
        sender.Hostmask.Returns("TestNick!user@host.com");
        return new CommandContext
        {
            Command = "info", ArgString = "", Args = [],
            Channel = null, Sender = sender, Bot = _bot,
            RawMessage = new IrcMessage("PRIVMSG", []),
        };
    }

    [Fact]
    public async Task Admin_IncludesStatsFields()
    {
        _state.Players.Add(new Player
        {
            Name = "AdminChar", Nick = "TestNick", Online = true, IsAdmin = true
        });
        await _command.Execute(MakeCtx(), CancellationToken.None);

        await _bot.Received().SendMessageAsync("TestNick",
            Arg.Is<string>(s =>
                s.Contains("Outgoing queue: 5") &&
                s.Contains("Bytes sent/received: 12345/67890") &&
                s.Contains("Uptime:")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task NonAdmin_WithAllowUserInfo_NoStats()
    {
        await _command.Execute(MakeCtx(), CancellationToken.None);

        await _bot.Received().SendMessageAsync("TestNick",
            Arg.Is<string>(s => s.Contains("IRPG bot v3.3") && !s.Contains("Outgoing queue")),
            Arg.Any<CancellationToken>());
    }
}
