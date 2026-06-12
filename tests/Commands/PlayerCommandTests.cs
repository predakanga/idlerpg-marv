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
    private readonly PlayerRepository _repo;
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
        var clock = new TestGameClock();
        var rng = new Random(42);

        _repo = new PlayerRepository();

        var messenger = new ChannelMessenger(_bot, config, new ModifierLog(null));
        var questEngine = new QuestEngine(_repo, clock, levelCalc, rng, config, messenger, []);
        _command = new LogoutCommand(_repo, questEngine, penaltyCalc, messenger);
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
        _repo.Add(new Player { Name = "Hero", Nick = "TestNick", Online = true, Next = 500 });
        await _command.Execute(MakeCtx(), CancellationToken.None);

        Assert.False(_repo["Hero"]!.Online);
        Assert.True(_repo["Hero"]!.Next > 500);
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
    private readonly PlayerRepository _repo;
    private readonly WhoamiCommand _command;

    public WhoamiCommandTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var config = new IdleRpgConfig { BotChan = "#test" };
        _repo = new PlayerRepository();

        var messenger = new ChannelMessenger(_bot, config, new ModifierLog(null));
        _command = new WhoamiCommand(_repo, messenger);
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
        _repo.Add(new Player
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
    private readonly PlayerRepository _repo;
    private readonly NewpassCommand _command;

    public NewpassCommandTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var config = new IdleRpgConfig { BotChan = "#test" };
        _repo = new PlayerRepository();

        var messenger = new ChannelMessenger(_bot, config, new ModifierLog(null));
        _command = new NewpassCommand(_repo, new PasswordService(), messenger);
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
        _repo.Add(new Player { Name = "Hero", Nick = "TestNick", Online = true, Pass = "old" });
        await _command.Execute(MakeCtx("newpass123"), CancellationToken.None);

        Assert.NotEqual("old", _repo["Hero"]!.Pass);
        await _bot.Received().SendMessageAsync("TestNick",
            "Your password was changed.", Arg.Any<CancellationToken>());
    }
}

public class AlignCommandTests
{
    private readonly IBot _bot;
    private readonly PlayerRepository _repo;
    private readonly AlignCommand _command;

    public AlignCommandTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var config = new IdleRpgConfig { BotChan = "#test" };
        _repo = new PlayerRepository();

        var messenger = new ChannelMessenger(_bot, config, new ModifierLog(null));
        _command = new AlignCommand(_repo, messenger);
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
        _repo.Add(new Player { Name = "Hero", Nick = "TestNick", Online = true });
        await _command.Execute(MakeCtx("evil"), CancellationToken.None);

        Assert.Equal(Alignment.Evil, _repo["Hero"]!.Alignment);
    }
}

public class RemovemeCommandTests
{
    private readonly IBot _bot;
    private readonly PlayerRepository _repo;
    private readonly RemovemeCommand _command;

    public RemovemeCommandTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var config = new IdleRpgConfig { BotChan = "#test" };
        _repo = new PlayerRepository();

        var messenger = new ChannelMessenger(_bot, config, new ModifierLog(null));
        _command = new RemovemeCommand(_repo, messenger);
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
        _repo.Add(new Player { Name = "Hero", Nick = "TestNick", Online = true, Class = "Warrior" });
        await _command.Execute(MakeCtx(), CancellationToken.None);

        Assert.Null(_repo["Hero"]);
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
        var clock = new TestGameClock();
        var rng = new Random(42);
        var repo = new PlayerRepository();

        var messenger = new ChannelMessenger(_bot, config, new ModifierLog(null));
        var questEngine = new QuestEngine(repo, clock, levelCalc, rng, config, messenger, []);
        _command = new QuestCommand(questEngine, clock, config, messenger);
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
        var repo = new PlayerRepository();

        var messenger = new ChannelMessenger(_bot, _config, new ModifierLog(null));
        _command = new HelpCommand(repo, _config, messenger);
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
    private readonly PlayerRepository _repo;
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
        var clock = new TestGameClock();
        var rng = new Random(42);

        _repo = new PlayerRepository();

        var messenger = new ChannelMessenger(_bot, config, new ModifierLog(null));
        var registerCommand = new RegisterCommand(_repo, clock, rng, "IdleBot", config, _bot, new PasswordService(), messenger, new ChannelTracker());
        _command = new InfoCommand(_repo, registerCommand, config, _bot, messenger);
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
        _repo.Add(new Player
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
