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
using NSubstitute;
using Xunit;

namespace Marv.Plugins.IdleRpg.Tests.Commands.Admin;

public class DelCommandTests
{
    private readonly IBot _bot;
    private readonly GameState _state;
    private readonly DelCommand _command;

    public DelCommandTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var config = new IdleRpgConfig { BotChan = "#test", Owner = "AdminChar" };
        var levelCalc = new LevelCalculator(config.RpBase, config.RpStep, config.RpPenStep);
        _state = new GameState
        {
            Clock = new TestGameClock(),
            Players = new PlayerRepository(),
            LevelCalc = levelCalc,
            ModLog = new ModifierLog(null),
            PrimNick = "IdleBot",
        };

        _state.Players.Add(new Player { Name = "AdminChar", Nick = "Admin", Online = true, IsAdmin = true });

        var messenger = new ChannelMessenger(_bot, config, _state.ModLog, _state);
        _command = new DelCommand(_state, messenger);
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
        _state.Players.Add(new Player { Name = "Regular", Nick = "User", Online = true });
        await _command.Execute(MakeCtx("User", "SomePlayer"), CancellationToken.None);

        await _bot.Received().SendMessageAsync("User",
            "You don't have access to DEL.", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Admin_RemovesPlayer()
    {
        _state.Players.Add(new Player { Name = "Target" });
        await _command.Execute(MakeCtx("Admin", "Target"), CancellationToken.None);

        Assert.Null(_state.Players["Target"]);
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
    private readonly GameState _state;
    private readonly MkadminCommand _command;

    public MkadminCommandTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var config = new IdleRpgConfig { BotChan = "#test", Owner = "AdminChar" };
        var levelCalc = new LevelCalculator(config.RpBase, config.RpStep, config.RpPenStep);
        _state = new GameState
        {
            Clock = new TestGameClock(),
            Players = new PlayerRepository(),
            LevelCalc = levelCalc,
            ModLog = new ModifierLog(null),
            PrimNick = "IdleBot",
        };
        _state.Players.Add(new Player { Name = "AdminChar", Nick = "Admin", Online = true, IsAdmin = true });

        var messenger = new ChannelMessenger(_bot, config, _state.ModLog, _state);
        _command = new MkadminCommand(_state, config, messenger);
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
        _state.Players.Add(new Player { Name = "Regular" });
        await _command.Execute(MakeCtx("Admin", "Regular"), CancellationToken.None);

        Assert.True(_state.Players["Regular"]!.IsAdmin);
    }
}

public class DeladminCommandTests
{
    private readonly IBot _bot;
    private readonly GameState _state;
    private readonly DeladminCommand _command;

    public DeladminCommandTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var config = new IdleRpgConfig { BotChan = "#test", Owner = "AdminChar" };
        var levelCalc = new LevelCalculator(config.RpBase, config.RpStep, config.RpPenStep);
        _state = new GameState
        {
            Clock = new TestGameClock(),
            Players = new PlayerRepository(),
            LevelCalc = levelCalc,
            ModLog = new ModifierLog(null),
            PrimNick = "IdleBot",
        };
        _state.Players.Add(new Player { Name = "AdminChar", Nick = "Admin", Online = true, IsAdmin = true });

        var messenger = new ChannelMessenger(_bot, config, _state.ModLog, _state);
        _command = new DeladminCommand(_state, config, messenger);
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
        Assert.True(_state.Players["AdminChar"]!.IsAdmin);
    }
}

public class PushCommandTests
{
    private readonly IBot _bot;
    private readonly GameState _state;
    private readonly PushCommand _command;

    public PushCommandTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var config = new IdleRpgConfig { BotChan = "#test", Owner = "AdminChar" };
        var levelCalc = new LevelCalculator(config.RpBase, config.RpStep, config.RpPenStep);
        _state = new GameState
        {
            Clock = new TestGameClock(),
            Players = new PlayerRepository(),
            LevelCalc = levelCalc,
            ModLog = new ModifierLog(null),
            PrimNick = "IdleBot",
        };
        _state.Players.Add(new Player { Name = "AdminChar", Nick = "Admin", Online = true, IsAdmin = true });

        var messenger = new ChannelMessenger(_bot, config, _state.ModLog, _state);
        _command = new PushCommand(_state, messenger);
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
        _state.Players.Add(new Player { Name = "Target", Level = 5, Next = 1000 });
        await _command.Execute(MakeCtx("Admin", "Target", "200"), CancellationToken.None);

        Assert.Equal(800, _state.Players["Target"]!.Next);
    }

    [Fact]
    public async Task OverTtl_SetsToZero()
    {
        _state.Players.Add(new Player { Name = "Target", Level = 5, Next = 100 });
        await _command.Execute(MakeCtx("Admin", "Target", "500"), CancellationToken.None);

        Assert.Equal(0, _state.Players["Target"]!.Next);
    }
}

public class PauseCommandTests
{
    private readonly IBot _bot;
    private readonly GameState _state;
    private readonly PauseCommand _command;

    public PauseCommandTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var config = new IdleRpgConfig { BotChan = "#test", Owner = "AdminChar" };
        var levelCalc = new LevelCalculator(config.RpBase, config.RpStep, config.RpPenStep);
        _state = new GameState
        {
            Clock = new TestGameClock(),
            Players = new PlayerRepository(),
            LevelCalc = levelCalc,
            ModLog = new ModifierLog(null),
            PrimNick = "IdleBot",
        };
        _state.Players.Add(new Player { Name = "AdminChar", Nick = "Admin", Online = true, IsAdmin = true });

        var messenger = new ChannelMessenger(_bot, config, _state.ModLog, _state);
        _command = new PauseCommand(_state, messenger);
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
        Assert.False(_state.PauseMode);
        await _command.Execute(MakeCtx(), CancellationToken.None);
        Assert.True(_state.PauseMode);

        await _command.Execute(MakeCtx(), CancellationToken.None);
        Assert.False(_state.PauseMode);
    }
}

public class SilentCommandTests
{
    private readonly IBot _bot;
    private readonly GameState _state;
    private readonly SilentCommand _command;

    public SilentCommandTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var config = new IdleRpgConfig { BotChan = "#test", Owner = "AdminChar" };
        var levelCalc = new LevelCalculator(config.RpBase, config.RpStep, config.RpPenStep);
        _state = new GameState
        {
            Clock = new TestGameClock(),
            Players = new PlayerRepository(),
            LevelCalc = levelCalc,
            ModLog = new ModifierLog(null),
            PrimNick = "IdleBot",
        };
        _state.Players.Add(new Player { Name = "AdminChar", Nick = "Admin", Online = true, IsAdmin = true });

        var messenger = new ChannelMessenger(_bot, config, _state.ModLog, _state);
        _command = new SilentCommand(_state, messenger);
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
        Assert.Equal(SilentModeFlags.Private, _state.SilentMode);
    }
}

public class ChclassCommandTests
{
    private readonly IBot _bot;
    private readonly GameState _state;
    private readonly ChclassCommand _command;

    public ChclassCommandTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var config = new IdleRpgConfig { BotChan = "#test", Owner = "AdminChar" };
        var levelCalc = new LevelCalculator(config.RpBase, config.RpStep, config.RpPenStep);
        _state = new GameState
        {
            Clock = new TestGameClock(),
            Players = new PlayerRepository(),
            LevelCalc = levelCalc,
            ModLog = new ModifierLog(null),
            PrimNick = "IdleBot",
        };
        _state.Players.Add(new Player { Name = "AdminChar", Nick = "Admin", Online = true, IsAdmin = true });

        var messenger = new ChannelMessenger(_bot, config, _state.ModLog, _state);
        _command = new ChclassCommand(_state, messenger);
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
        _state.Players.Add(new Player { Name = "Target", Class = "Old" });
        await _command.Execute(MakeCtx("Admin", "Target", "God", "of", "Thunder"), CancellationToken.None);

        Assert.Equal("God of Thunder", _state.Players["Target"]!.Class);
    }
}

public class ChuserCommandTests
{
    private readonly IBot _bot;
    private readonly GameState _state;
    private readonly ChuserCommand _command;

    public ChuserCommandTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var config = new IdleRpgConfig { BotChan = "#test", Owner = "AdminChar" };
        var levelCalc = new LevelCalculator(config.RpBase, config.RpStep, config.RpPenStep);
        _state = new GameState
        {
            Clock = new TestGameClock(),
            Players = new PlayerRepository(),
            LevelCalc = levelCalc,
            ModLog = new ModifierLog(null),
            PrimNick = "IdleBot",
        };
        _state.Players.Add(new Player { Name = "AdminChar", Nick = "Admin", Online = true, IsAdmin = true });

        var messenger = new ChannelMessenger(_bot, config, _state.ModLog, _state);
        _command = new ChuserCommand(_state, messenger);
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
        _state.Players.Add(new Player { Name = "OldName", Class = "Warrior" });
        await _command.Execute(MakeCtx("Admin", "OldName", "NewName"), CancellationToken.None);

        Assert.Null(_state.Players["OldName"]);
        Assert.NotNull(_state.Players["NewName"]);
        Assert.Equal("NewName", _state.Players["NewName"]!.Name);
    }
}

public class MoveCommandTests
{
    private readonly IBot _bot;
    private readonly GameState _state;
    private readonly MoveCommand _command;

    public MoveCommandTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var config = new IdleRpgConfig { BotChan = "#test", Owner = "AdminChar" };
        var levelCalc = new LevelCalculator(config.RpBase, config.RpStep, config.RpPenStep);
        _state = new GameState
        {
            Clock = new TestGameClock(),
            Players = new PlayerRepository(),
            LevelCalc = levelCalc,
            ModLog = new ModifierLog(null),
            PrimNick = "IdleBot",
        };
        _state.Players.Add(new Player { Name = "AdminChar", Nick = "Admin", Online = true, IsAdmin = true });

        var messenger = new ChannelMessenger(_bot, config, _state.ModLog, _state);
        _command = new MoveCommand(_state, messenger);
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
        _state.Players.Add(new Player { Name = "Target" });
        await _command.Execute(MakeCtx("Admin", "Target", "100", "200"), CancellationToken.None);

        Assert.Equal(100, _state.Players["Target"]!.X);
        Assert.Equal(200, _state.Players["Target"]!.Y);
    }
}

public class FightCommandTests
{
    private readonly IBot _bot;
    private readonly GameState _state;
    private readonly FightCommand _command;

    public FightCommandTests()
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
        _command = new FightCommand(_state, messenger);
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
        _state.Players.Add(new Player { Name = "Target" });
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
        _command = new TeleportCommand(state, messenger);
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
    private readonly GameState _state;
    private readonly ClearqCommand _command;

    public ClearqCommandTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var config = new IdleRpgConfig { BotChan = "#test", Owner = "AdminChar" };
        var levelCalc = new LevelCalculator(config.RpBase, config.RpStep, config.RpPenStep);
        _state = new GameState
        {
            Clock = new TestGameClock(),
            Players = new PlayerRepository(),
            LevelCalc = levelCalc,
            ModLog = new ModifierLog(null),
            PrimNick = "IdleBot",
        };
        _state.Players.Add(new Player { Name = "AdminChar", Nick = "Admin", Online = true, IsAdmin = true });

        var messenger = new ChannelMessenger(_bot, config, _state.ModLog, _state);
        _command = new ClearqCommand(_state, _bot, messenger);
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
        _state.Players.Add(new Player { Name = "Regular", Nick = "User", Online = true });
        await _command.Execute(MakeCtx("User"), CancellationToken.None);

        await _bot.DidNotReceive().ClearOutboundQueueAsync(Arg.Any<CancellationToken>());
        await _bot.Received().SendMessageAsync("User",
            "You do not have access to CLEARQ.", Arg.Any<CancellationToken>());
    }
}

public class RehashCommandTests
{
    private readonly IBot _bot;
    private readonly GameState _state;

    public RehashCommandTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        var config = new IdleRpgConfig { BotChan = "#test", Owner = "AdminChar" };
        var levelCalc = new LevelCalculator(config.RpBase, config.RpStep, config.RpPenStep);
        _state = new GameState
        {
            Clock = new TestGameClock(),
            Players = new PlayerRepository(),
            LevelCalc = levelCalc,
            ModLog = new ModifierLog(null),
            PrimNick = "IdleBot",
        };
        _state.Players.Add(new Player { Name = "AdminChar", Nick = "Admin", Online = true, IsAdmin = true });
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
    public async Task Admin_InvokesCallbackAndConfirms()
    {
        var rehashed = false;
        var config = new IdleRpgConfig { BotChan = "#test" };
        var messenger = new ChannelMessenger(_bot, config, _state.ModLog, _state);
        var command = new RehashCommand(_state, messenger, () => rehashed = true);

        await command.Execute(MakeCtx("Admin"), CancellationToken.None);

        Assert.True(rehashed);
        await _bot.Received().SendMessageAsync("Admin",
            "Reread config file.", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task NonAdmin_Rejected()
    {
        _state.Players.Add(new Player { Name = "Regular", Nick = "User", Online = true });
        var config = new IdleRpgConfig { BotChan = "#test" };
        var messenger = new ChannelMessenger(_bot, config, _state.ModLog, _state);
        var command = new RehashCommand(_state, messenger);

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
