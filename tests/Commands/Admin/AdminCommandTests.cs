using Marv.Core.Platform;
using Marv.Core.Plugin;
using Marv.Core.Protocol;
using Marv.Plugins.IdleRpg.Commands.Admin;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Persistence;
using Marv.Plugins.IdleRpg.Security;
using Marv.Plugins.IdleRpg.Services;
using Marv.Plugins.IdleRpg.Tests.Services;
using Microsoft.Extensions.Options;
using NSubstitute;
using Xunit;

namespace Marv.Plugins.IdleRpg.Tests.Commands.Admin;

public class DelCommandTests
{
    private readonly IBot _bot;
    private readonly PlayerRepository _repo;
    private readonly DelCommand _command;

    public DelCommandTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var config = new IdleRpgConfig { BotChan = "#test", Owner = "AdminChar" };
        _repo = TestFactory.EmptyRepo();

        _repo.Add(new Player { Name = "AdminChar", Nick = "Admin", Online = true, IsAdmin = true });

        var messenger = new ChannelMessenger(_bot, config, TestFactory.ModLog());
        _command = new DelCommand(_repo, messenger);
    }

    private CommandContext MakeCtx(string nick, params string[] args)
    {
        var sender = Substitute.For<IUser>();
        sender.Nick.Returns(nick);
        sender.Hostmask.Returns($"{nick}!user@host.com");
        return new CommandContext
        {
            Command = "del", ArgString = string.Join(" ", args), Args = args.ToList(),
            Channel = null, Sender = sender, Bot = _bot,
            RawMessage = new IrcMessage("PRIVMSG", []),
        };
    }

    [Fact]
    public async Task NonAdmin_Rejected()
    {
        _repo.Add(new Player { Name = "Regular", Nick = "User", Online = true });
        await _command.Execute(MakeCtx("User", "SomePlayer"), CancellationToken.None);

        await _bot.Received().SendMessageAsync("User",
            "You don't have access to DEL.", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Admin_RemovesPlayer()
    {
        _repo.Add(new Player { Name = "Target" });
        await _command.Execute(MakeCtx("Admin", "Target"), CancellationToken.None);

        Assert.Null(_repo["Target"]);
    }

    [Fact]
    public async Task NoSuchAccount_ShowsError()
    {
        await _command.Execute(MakeCtx("Admin", "Nobody"), CancellationToken.None);

        await _bot.Received().SendMessageAsync("Admin",
            "No such account Nobody.", Arg.Any<CancellationToken>());
    }
}

public class MkadminCommandTests
{
    private readonly IBot _bot;
    private readonly PlayerRepository _repo;
    private readonly MkadminCommand _command;

    public MkadminCommandTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var config = new IdleRpgConfig { BotChan = "#test", Owner = "AdminChar" };
        _repo = TestFactory.EmptyRepo();
        _repo.Add(new Player { Name = "AdminChar", Nick = "Admin", Online = true, IsAdmin = true });

        var messenger = new ChannelMessenger(_bot, config, TestFactory.ModLog());
        _command = new MkadminCommand(_repo, config, messenger);
    }

    private CommandContext MakeCtx(string nick, params string[] args)
    {
        var sender = Substitute.For<IUser>();
        sender.Nick.Returns(nick);
        sender.Hostmask.Returns($"{nick}!user@host.com");
        return new CommandContext
        {
            Command = "mkadmin", ArgString = string.Join(" ", args), Args = args.ToList(),
            Channel = null, Sender = sender, Bot = _bot,
            RawMessage = new IrcMessage("PRIVMSG", []),
        };
    }

    [Fact]
    public async Task OwnerOnly_GrantsAdmin()
    {
        _repo.Add(new Player { Name = "Regular" });
        await _command.Execute(MakeCtx("Admin", "Regular"), CancellationToken.None);

        Assert.True(_repo["Regular"]!.IsAdmin);
    }
}

public class DeladminCommandTests
{
    private readonly IBot _bot;
    private readonly PlayerRepository _repo;
    private readonly DeladminCommand _command;

    public DeladminCommandTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var config = new IdleRpgConfig { BotChan = "#test", Owner = "AdminChar" };
        _repo = TestFactory.EmptyRepo();
        _repo.Add(new Player { Name = "AdminChar", Nick = "Admin", Online = true, IsAdmin = true });

        var messenger = new ChannelMessenger(_bot, config, TestFactory.ModLog());
        _command = new DeladminCommand(_repo, config, messenger);
    }

    private CommandContext MakeCtx(string nick, params string[] args)
    {
        var sender = Substitute.For<IUser>();
        sender.Nick.Returns(nick);
        sender.Hostmask.Returns($"{nick}!user@host.com");
        return new CommandContext
        {
            Command = "deladmin", ArgString = string.Join(" ", args), Args = args.ToList(),
            Channel = null, Sender = sender, Bot = _bot,
            RawMessage = new IrcMessage("PRIVMSG", []),
        };
    }

    [Fact]
    public async Task CannotRemoveOwner()
    {
        await _command.Execute(MakeCtx("Admin", "AdminChar"), CancellationToken.None);

        await _bot.Received().SendMessageAsync("Admin",
            "Cannot DELADMIN owner account.", Arg.Any<CancellationToken>());
        Assert.True(_repo["AdminChar"]!.IsAdmin);
    }
}

public class PushCommandTests
{
    private readonly IBot _bot;
    private readonly PlayerRepository _repo;
    private readonly PushCommand _command;

    public PushCommandTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var config = new IdleRpgConfig { BotChan = "#test", Owner = "AdminChar" };
        _repo = TestFactory.EmptyRepo();
        _repo.Add(new Player { Name = "AdminChar", Nick = "Admin", Online = true, IsAdmin = true });

        var messenger = new ChannelMessenger(_bot, config, TestFactory.ModLog());
        _command = new PushCommand(_repo, messenger);
    }

    private CommandContext MakeCtx(string nick, params string[] args)
    {
        var sender = Substitute.For<IUser>();
        sender.Nick.Returns(nick);
        sender.Hostmask.Returns($"{nick}!user@host.com");
        return new CommandContext
        {
            Command = "push", ArgString = string.Join(" ", args), Args = args.ToList(),
            Channel = null, Sender = sender, Bot = _bot,
            RawMessage = new IrcMessage("PRIVMSG", []),
        };
    }

    [Fact]
    public async Task ReducesTtl()
    {
        _repo.Add(new Player { Name = "Target", Level = 5, Next = 1000 });
        await _command.Execute(MakeCtx("Admin", "Target", "200"), CancellationToken.None);

        Assert.Equal(800, _repo["Target"]!.Next);
    }

    [Fact]
    public async Task OverTtl_SetsToZero()
    {
        _repo.Add(new Player { Name = "Target", Level = 5, Next = 100 });
        await _command.Execute(MakeCtx("Admin", "Target", "500"), CancellationToken.None);

        Assert.Equal(0, _repo["Target"]!.Next);
    }
}

public class PauseCommandTests
{
    private readonly IBot _bot;
    private readonly IdleRpgConfig _config;
    private readonly PlayerRepository _repo;
    private readonly PauseCommand _command;

    public PauseCommandTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        _config = new IdleRpgConfig { BotChan = "#test", Owner = "AdminChar" };
        _repo = TestFactory.EmptyRepo();
        _repo.Add(new Player { Name = "AdminChar", Nick = "Admin", Online = true, IsAdmin = true });

        var messenger = new ChannelMessenger(_bot, _config, TestFactory.ModLog());
        _command = new PauseCommand(_repo, _config, messenger);
    }

    private CommandContext MakeCtx()
    {
        var sender = Substitute.For<IUser>();
        sender.Nick.Returns("Admin");
        sender.Hostmask.Returns("Admin!user@host.com");
        return new CommandContext
        {
            Command = "pause", ArgString = "", Args = [],
            Channel = null, Sender = sender, Bot = _bot,
            RawMessage = new IrcMessage("PRIVMSG", []),
        };
    }

    [Fact]
    public async Task Toggles()
    {
        Assert.False(_config.PauseMode);
        await _command.Execute(MakeCtx(), CancellationToken.None);
        Assert.True(_config.PauseMode);

        await _command.Execute(MakeCtx(), CancellationToken.None);
        Assert.False(_config.PauseMode);
    }
}

public class SilentCommandTests
{
    private readonly IBot _bot;
    private readonly IdleRpgConfig _config;
    private readonly PlayerRepository _repo;
    private readonly SilentCommand _command;

    public SilentCommandTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        _config = new IdleRpgConfig { BotChan = "#test", Owner = "AdminChar" };
        _repo = TestFactory.EmptyRepo();
        _repo.Add(new Player { Name = "AdminChar", Nick = "Admin", Online = true, IsAdmin = true });

        var messenger = new ChannelMessenger(_bot, _config, TestFactory.ModLog());
        _command = new SilentCommand(_repo, _config, messenger);
    }

    private CommandContext MakeCtx(params string[] args)
    {
        var sender = Substitute.For<IUser>();
        sender.Nick.Returns("Admin");
        sender.Hostmask.Returns("Admin!user@host.com");
        return new CommandContext
        {
            Command = "silent", ArgString = string.Join(" ", args), Args = args.ToList(),
            Channel = null, Sender = sender, Bot = _bot,
            RawMessage = new IrcMessage("PRIVMSG", []),
        };
    }

    [Fact]
    public async Task SetsMode()
    {
        await _command.Execute(MakeCtx("2"), CancellationToken.None);
        Assert.Equal(SilentModeFlags.Private, _config.SilentMode);
    }
}

public class ChclassCommandTests
{
    private readonly IBot _bot;
    private readonly PlayerRepository _repo;
    private readonly ChclassCommand _command;

    public ChclassCommandTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var config = new IdleRpgConfig { BotChan = "#test", Owner = "AdminChar" };
        _repo = TestFactory.EmptyRepo();
        _repo.Add(new Player { Name = "AdminChar", Nick = "Admin", Online = true, IsAdmin = true });

        var messenger = new ChannelMessenger(_bot, config, TestFactory.ModLog());
        _command = new ChclassCommand(_repo, messenger);
    }

    private CommandContext MakeCtx(string nick, params string[] args)
    {
        var sender = Substitute.For<IUser>();
        sender.Nick.Returns(nick);
        sender.Hostmask.Returns($"{nick}!user@host.com");
        return new CommandContext
        {
            Command = "chclass", ArgString = string.Join(" ", args), Args = args.ToList(),
            Channel = null, Sender = sender, Bot = _bot,
            RawMessage = new IrcMessage("PRIVMSG", []),
        };
    }

    [Fact]
    public async Task ChangesClass()
    {
        _repo.Add(new Player { Name = "Target", Class = "Old" });
        await _command.Execute(MakeCtx("Admin", "Target", "God", "of", "Thunder"), CancellationToken.None);

        Assert.Equal("God of Thunder", _repo["Target"]!.Class);
    }
}

public class ChuserCommandTests
{
    private readonly IBot _bot;
    private readonly PlayerRepository _repo;
    private readonly ChuserCommand _command;

    public ChuserCommandTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var config = new IdleRpgConfig { BotChan = "#test", Owner = "AdminChar" };
        _repo = TestFactory.EmptyRepo();
        _repo.Add(new Player { Name = "AdminChar", Nick = "Admin", Online = true, IsAdmin = true });

        var messenger = new ChannelMessenger(_bot, config, TestFactory.ModLog());
        _command = new ChuserCommand(_repo, messenger);
    }

    private CommandContext MakeCtx(string nick, params string[] args)
    {
        var sender = Substitute.For<IUser>();
        sender.Nick.Returns(nick);
        sender.Hostmask.Returns($"{nick}!user@host.com");
        return new CommandContext
        {
            Command = "chuser", ArgString = string.Join(" ", args), Args = args.ToList(),
            Channel = null, Sender = sender, Bot = _bot,
            RawMessage = new IrcMessage("PRIVMSG", []),
        };
    }

    [Fact]
    public async Task RenamesAccount()
    {
        _repo.Add(new Player { Name = "OldName", Class = "Warrior" });
        await _command.Execute(MakeCtx("Admin", "OldName", "NewName"), CancellationToken.None);

        Assert.Null(_repo["OldName"]);
        Assert.NotNull(_repo["NewName"]);
        Assert.Equal("NewName", _repo["NewName"]!.Name);
    }
}

public class MoveCommandTests
{
    private readonly IBot _bot;
    private readonly PlayerRepository _repo;
    private readonly MoveCommand _command;

    public MoveCommandTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var config = new IdleRpgConfig { BotChan = "#test", Owner = "AdminChar" };
        _repo = TestFactory.EmptyRepo();
        _repo.Add(new Player { Name = "AdminChar", Nick = "Admin", Online = true, IsAdmin = true });

        var messenger = new ChannelMessenger(_bot, config, TestFactory.ModLog());
        _command = new MoveCommand(_repo, messenger);
    }

    private CommandContext MakeCtx(string nick, params string[] args)
    {
        var sender = Substitute.For<IUser>();
        sender.Nick.Returns(nick);
        sender.Hostmask.Returns($"{nick}!user@host.com");
        return new CommandContext
        {
            Command = "move", ArgString = string.Join(" ", args), Args = args.ToList(),
            Channel = null, Sender = sender, Bot = _bot,
            RawMessage = new IrcMessage("PRIVMSG", []),
        };
    }

    [Fact]
    public async Task SetsCoordinates()
    {
        _repo.Add(new Player { Name = "Target" });
        await _command.Execute(MakeCtx("Admin", "Target", "100", "200"), CancellationToken.None);

        Assert.Equal(100, _repo["Target"]!.X);
        Assert.Equal(200, _repo["Target"]!.Y);
    }
}

public class FightCommandTests
{
    private readonly IBot _bot;
    private readonly PlayerRepository _repo;
    private readonly FightCommand _command;

    public FightCommandTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var config = new IdleRpgConfig { BotChan = "#test" };
        _repo = TestFactory.EmptyRepo();

        var messenger = new ChannelMessenger(_bot, config, TestFactory.ModLog());
        _command = new FightCommand(_repo, messenger);
    }

    private CommandContext MakeCtx(string nick, params string[] args)
    {
        var sender = Substitute.For<IUser>();
        sender.Nick.Returns(nick);
        sender.Hostmask.Returns($"{nick}!user@host.com");
        return new CommandContext
        {
            Command = "fight", ArgString = string.Join(" ", args), Args = args.ToList(),
            Channel = null, Sender = sender, Bot = _bot,
            RawMessage = new IrcMessage("PRIVMSG", []),
        };
    }

    [Fact]
    public async Task Stub_NotEligible()
    {
        _repo.Add(new Player { Name = "Target" });
        await _command.Execute(MakeCtx("User", "Target"), CancellationToken.None);

        await _bot.Received().SendMessageAsync("User",
            "You are not eligible to use FIGHT.", Arg.Any<CancellationToken>());
    }
}

public class TeleportCommandTests
{
    private readonly IBot _bot;
    private readonly TeleportCommand _command;

    public TeleportCommandTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var config = new IdleRpgConfig { BotChan = "#test" };
        var repo = TestFactory.EmptyRepo();

        var messenger = new ChannelMessenger(_bot, config, TestFactory.ModLog());
        _command = new TeleportCommand(repo, messenger);
    }

    private CommandContext MakeCtx(string nick, params string[] args)
    {
        var sender = Substitute.For<IUser>();
        sender.Nick.Returns(nick);
        sender.Hostmask.Returns($"{nick}!user@host.com");
        return new CommandContext
        {
            Command = "teleport", ArgString = string.Join(" ", args), Args = args.ToList(),
            Channel = null, Sender = sender, Bot = _bot,
            RawMessage = new IrcMessage("PRIVMSG", []),
        };
    }

    [Fact]
    public async Task Stub_NotEligible()
    {
        await _command.Execute(MakeCtx("User", "100", "200"), CancellationToken.None);

        await _bot.Received().SendMessageAsync("User",
            "You are not eligible to use TELEPORT.", Arg.Any<CancellationToken>());
    }
}

public class ClearqCommandTests
{
    private readonly IBot _bot;
    private readonly PlayerRepository _repo;
    private readonly ClearqCommand _command;

    public ClearqCommandTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var config = new IdleRpgConfig { BotChan = "#test", Owner = "AdminChar" };
        _repo = TestFactory.EmptyRepo();
        _repo.Add(new Player { Name = "AdminChar", Nick = "Admin", Online = true, IsAdmin = true });

        var messenger = new ChannelMessenger(_bot, config, TestFactory.ModLog());
        _command = new ClearqCommand(_repo, _bot, messenger);
    }

    private CommandContext MakeCtx(string nick)
    {
        var sender = Substitute.For<IUser>();
        sender.Nick.Returns(nick);
        sender.Hostmask.Returns($"{nick}!user@host.com");
        return new CommandContext
        {
            Command = "clearq", ArgString = "", Args = [],
            Channel = null, Sender = sender, Bot = _bot,
            RawMessage = new IrcMessage("PRIVMSG", []),
        };
    }

    [Fact]
    public async Task Admin_ClearsQueueAndNotifies()
    {
        await _command.Execute(MakeCtx("Admin"), CancellationToken.None);

        await _bot.Received().ClearOutboundQueueAsync(Arg.Any<CancellationToken>());
        await _bot.Received().SendMessageAsync("#test",
            Arg.Is<string>(s => s.Contains("Outgoing message queue cleared")),
            Arg.Any<CancellationToken>());
        await _bot.Received().SendMessageAsync("Admin",
            "Outgoing message queue cleared.", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task NonAdmin_Rejected()
    {
        _repo.Add(new Player { Name = "Regular", Nick = "User", Online = true });
        await _command.Execute(MakeCtx("User"), CancellationToken.None);

        await _bot.DidNotReceive().ClearOutboundQueueAsync(Arg.Any<CancellationToken>());
        await _bot.Received().SendMessageAsync("User",
            "You do not have access to CLEARQ.", Arg.Any<CancellationToken>());
    }
}

public class RehashCommandTests
{
    private readonly IBot _bot;
    private readonly PlayerRepository _repo;

    public RehashCommandTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var config = new IdleRpgConfig { BotChan = "#test", Owner = "AdminChar" };
        _repo = TestFactory.EmptyRepo();
        _repo.Add(new Player { Name = "AdminChar", Nick = "Admin", Online = true, IsAdmin = true });
    }

    private CommandContext MakeCtx(string nick)
    {
        var sender = Substitute.For<IUser>();
        sender.Nick.Returns(nick);
        sender.Hostmask.Returns($"{nick}!user@host.com");
        return new CommandContext
        {
            Command = "rehash", ArgString = "", Args = [],
            Channel = null, Sender = sender, Bot = _bot,
            RawMessage = new IrcMessage("PRIVMSG", []),
        };
    }

    [Fact]
    public async Task Admin_CopiesConfigAndConfirms()
    {
        var config = new IdleRpgConfig { BotChan = "#test", RpBase = 600 };
        var updatedConfig = new IdleRpgConfig { BotChan = "#test", RpBase = 1200 };
        var monitor = Substitute.For<IOptionsMonitor<IdleRpgConfig>>();
        monitor.CurrentValue.Returns(updatedConfig);

        var messenger = new ChannelMessenger(_bot, config, TestFactory.ModLog());
        var command = new RehashCommand(_repo, messenger, config, monitor);

        await command.Execute(MakeCtx("Admin"), CancellationToken.None);

        Assert.Equal(1200, config.RpBase);
        await _bot.Received().SendMessageAsync("Admin",
            "Reread config file.", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task NonAdmin_Rejected()
    {
        _repo.Add(new Player { Name = "Regular", Nick = "User", Online = true });
        var config = new IdleRpgConfig { BotChan = "#test" };
        var monitor = Substitute.For<IOptionsMonitor<IdleRpgConfig>>();
        monitor.CurrentValue.Returns(config);

        var messenger = new ChannelMessenger(_bot, config, TestFactory.ModLog());
        var command = new RehashCommand(_repo, messenger, config, monitor);

        await command.Execute(MakeCtx("User"), CancellationToken.None);

        await _bot.Received().SendMessageAsync("User",
            "You don't have access to REHASH.", Arg.Any<CancellationToken>());
    }
}

public class ConfigCopyFromTests
{
    [Fact]
    public void CopyFrom_UpdatesSharedConfig()
    {
        var original = new IdleRpgConfig { BotChan = "#old", RpBase = 600 };
        var updated = new IdleRpgConfig { BotChan = "#new", RpBase = 1200 };

        original.CopyFrom(updated);

        Assert.Equal("#new", original.BotChan);
        Assert.Equal(1200, original.RpBase);
    }
}
