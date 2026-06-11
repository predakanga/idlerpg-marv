using Marv.Core.Platform;
using Marv.Core.Plugin;
using Marv.Core.Protocol;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Handlers;
using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Persistence;
using Marv.Plugins.IdleRpg.Security;
using Marv.Plugins.IdleRpg.Services;
using Marv.Plugins.IdleRpg.Tests.Services;
using NSubstitute;
using Xunit;

namespace Marv.Plugins.IdleRpg.Tests.Handlers;

public class AdminCommandHandlerTests
{
    private readonly IBot _bot;
    private readonly IdleRpgConfig _config;
    private readonly GameState _state;
    private readonly AdminCommandHandlers _handlers;

    public AdminCommandHandlerTests()
    {
        _bot = Substitute.For<IBot>();
        var self = Substitute.For<IUser>();
        self.Nick.Returns("IdleBot");
        _bot.Self.Returns(self);

        _config = new IdleRpgConfig { BotChan = "#test", Owner = "AdminChar" };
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

        _state.Players["AdminChar"] = new Player
        {
            Name = "AdminChar", Nick = "Admin", Online = true, IsAdmin = true
        };

        var messenger = new ChannelMessenger(_bot, _config, _state.ModLog, _state);
        var eventEngine = new EventEngine(_state, _config, messenger);
        var combatEngine = new CombatEngine(_state, _config, messenger);
        _handlers = new AdminCommandHandlers(_state, _config, _bot, eventEngine, combatEngine, new PasswordService(), messenger, Substitute.For<IPlayerStore>());
    }

    private CommandContext MakeCtx(string nick, string command, params string[] args)
    {
        var sender = Substitute.For<IUser>();
        sender.Nick.Returns(nick);
        sender.Hostmask.Returns($"{nick}!user@host.com");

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
    public async Task Del_NonAdmin_Rejected()
    {
        _state.Players["Regular"] = new Player { Name = "Regular", Nick = "User", Online = true };
        var ctx = MakeCtx("User", "del", "SomePlayer");
        await _handlers.HandleDel(ctx, CancellationToken.None);

        await _bot.Received().SendMessageAsync("User",
            "You don't have access to DEL.", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Del_Admin_RemovesPlayer()
    {
        _state.Players["Target"] = new Player { Name = "Target" };
        var ctx = MakeCtx("Admin", "del", "Target");
        await _handlers.HandleDel(ctx, CancellationToken.None);

        Assert.False(_state.Players.ContainsKey("Target"));
    }

    [Fact]
    public async Task Del_NoSuchAccount_ShowsError()
    {
        var ctx = MakeCtx("Admin", "del", "Nobody");
        await _handlers.HandleDel(ctx, CancellationToken.None);

        await _bot.Received().SendMessageAsync("Admin",
            "No such account Nobody.", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Mkadmin_OwnerOnly_GrantsAdmin()
    {
        _state.Players["Regular"] = new Player { Name = "Regular" };
        var ctx = MakeCtx("Admin", "mkadmin", "Regular");
        await _handlers.HandleMkadmin(ctx, CancellationToken.None);

        Assert.True(_state.Players["Regular"].IsAdmin);
    }

    [Fact]
    public async Task Deladmin_CannotRemoveOwner()
    {
        var ctx = MakeCtx("Admin", "deladmin", "AdminChar");
        await _handlers.HandleDeladmin(ctx, CancellationToken.None);

        await _bot.Received().SendMessageAsync("Admin",
            "Cannot DELADMIN owner account.", Arg.Any<CancellationToken>());
        Assert.True(_state.Players["AdminChar"].IsAdmin);
    }

    [Fact]
    public async Task Push_ReducesTtl()
    {
        _state.Players["Target"] = new Player { Name = "Target", Level = 5, Next = 1000 };
        var ctx = MakeCtx("Admin", "push", "Target", "200");
        await _handlers.HandlePush(ctx, CancellationToken.None);

        Assert.Equal(800, _state.Players["Target"].Next);
    }

    [Fact]
    public async Task Push_OverTtl_SetsToZero()
    {
        _state.Players["Target"] = new Player { Name = "Target", Level = 5, Next = 100 };
        var ctx = MakeCtx("Admin", "push", "Target", "500");
        await _handlers.HandlePush(ctx, CancellationToken.None);

        Assert.Equal(0, _state.Players["Target"].Next);
    }

    [Fact]
    public async Task Pause_Toggles()
    {
        Assert.False(_state.PauseMode);
        var ctx = MakeCtx("Admin", "pause");
        await _handlers.HandlePause(ctx, CancellationToken.None);
        Assert.True(_state.PauseMode);

        await _handlers.HandlePause(ctx, CancellationToken.None);
        Assert.False(_state.PauseMode);
    }

    [Fact]
    public async Task Silent_SetsMode()
    {
        var ctx = MakeCtx("Admin", "silent", "2");
        await _handlers.HandleSilent(ctx, CancellationToken.None);
        Assert.Equal(SilentModeFlags.Private, _state.SilentMode);
    }

    [Fact]
    public async Task Chclass_ChangesClass()
    {
        _state.Players["Target"] = new Player { Name = "Target", Class = "Old" };
        var ctx = MakeCtx("Admin", "chclass", "Target", "God", "of", "Thunder");
        await _handlers.HandleChclass(ctx, CancellationToken.None);

        Assert.Equal("God of Thunder", _state.Players["Target"].Class);
    }

    [Fact]
    public async Task Chuser_RenamesAccount()
    {
        _state.Players["OldName"] = new Player { Name = "OldName", Class = "Warrior" };
        var ctx = MakeCtx("Admin", "chuser", "OldName", "NewName");
        await _handlers.HandleChuser(ctx, CancellationToken.None);

        Assert.False(_state.Players.ContainsKey("OldName"));
        Assert.True(_state.Players.ContainsKey("NewName"));
        Assert.Equal("NewName", _state.Players["NewName"].Name);
    }

    [Fact]
    public async Task Move_SetsCoordinates()
    {
        _state.Players["Target"] = new Player { Name = "Target" };
        var ctx = MakeCtx("Admin", "move", "Target", "100", "200");
        await _handlers.HandleMove(ctx, CancellationToken.None);

        Assert.Equal(100, _state.Players["Target"].X);
        Assert.Equal(200, _state.Players["Target"].Y);
    }

    [Fact]
    public async Task Fight_Stub_NotEligible()
    {
        _state.Players["Target"] = new Player { Name = "Target" };
        var ctx = MakeCtx("User", "fight", "Target");
        await _handlers.HandleFight(ctx, CancellationToken.None);

        await _bot.Received().SendMessageAsync("User",
            "You are not eligible to use FIGHT.", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Teleport_Stub_NotEligible()
    {
        var ctx = MakeCtx("User", "teleport", "100", "200");
        await _handlers.HandleTeleport(ctx, CancellationToken.None);

        await _bot.Received().SendMessageAsync("User",
            "You are not eligible to use TELEPORT.", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Clearq_Admin_ClearsQueueAndNotifies()
    {
        var ctx = MakeCtx("Admin", "clearq");
        await _handlers.HandleClearq(ctx, CancellationToken.None);

        await _bot.Received().ClearOutboundQueueAsync(Arg.Any<CancellationToken>());
        await _bot.Received().SendMessageAsync("#test",
            Arg.Is<string>(s => s.Contains("Outgoing message queue cleared")),
            Arg.Any<CancellationToken>());
        await _bot.Received().SendMessageAsync("Admin",
            "Outgoing message queue cleared.", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Clearq_NonAdmin_Rejected()
    {
        _state.Players["Regular"] = new Player { Name = "Regular", Nick = "User", Online = true };
        var ctx = MakeCtx("User", "clearq");
        await _handlers.HandleClearq(ctx, CancellationToken.None);

        await _bot.DidNotReceive().ClearOutboundQueueAsync(Arg.Any<CancellationToken>());
        await _bot.Received().SendMessageAsync("User",
            "You do not have access to CLEARQ.", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Rehash_Admin_InvokesCallbackAndConfirms()
    {
        var rehashed = false;
        var messenger = new ChannelMessenger(_bot, _config, _state.ModLog, _state);
        var handlers = new AdminCommandHandlers(_state, _config, _bot,
            new EventEngine(_state, _config, messenger),
            new CombatEngine(_state, _config, messenger),
            new PasswordService(),
            messenger,
            Substitute.For<IPlayerStore>(),
            onRehash: () => rehashed = true);

        var ctx = MakeCtx("Admin", "rehash");
        await handlers.HandleRehash(ctx, CancellationToken.None);

        Assert.True(rehashed);
        await _bot.Received().SendMessageAsync("Admin",
            "Reread config file.", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Rehash_NonAdmin_Rejected()
    {
        _state.Players["Regular"] = new Player { Name = "Regular", Nick = "User", Online = true };
        var ctx = MakeCtx("User", "rehash");
        await _handlers.HandleRehash(ctx, CancellationToken.None);

        await _bot.Received().SendMessageAsync("User",
            "You don't have access to REHASH.", Arg.Any<CancellationToken>());
    }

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
