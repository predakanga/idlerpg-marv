using Marv.Core.Platform;
using Marv.Core.Plugin;
using Marv.Core.Protocol;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Persistence;
using Marv.Plugins.IdleRpg.Security;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Handlers;

/// <summary>
/// Handles admin commands sent as DMs to the bot:
/// DEL, DELOLD, MKADMIN, DELADMIN, HOG, CHPASS, CHUSER, CHCLASS,
/// PUSH, PAUSE, SILENT, CLEARQ, BACKUP, RELOADDB, DIE, RESTART,
/// JUMP, REHASH, IRC, TOPIC, MOVE, PIT, FIGHT, TELEPORT.
/// </summary>
public sealed class AdminCommandHandlers
{
    private readonly GameState _state;
    private readonly IdleRpgConfig _config;
    private readonly IBot _bot;
    private readonly EventEngine _events;
    private readonly CombatEngine _combat;
    private readonly PasswordService _passwords;
    private readonly IChannelMessenger _messenger;
    private readonly IPlayerStore _playerStore;
    private readonly Action? _onRehash;

    /// <summary>Creates a new handler instance.</summary>
    public AdminCommandHandlers(GameState state, IdleRpgConfig config, IBot bot, EventEngine events, CombatEngine combat, PasswordService passwords, IChannelMessenger messenger, IPlayerStore playerStore, Action? onRehash = null)
    {
        _state = state;
        _config = config;
        _bot = bot;
        _events = events;
        _combat = combat;
        _passwords = passwords;
        _messenger = messenger;
        _playerStore = playerStore;
        _onRehash = onRehash;
    }

    /// <summary>Handles the DEL command.</summary>
    public async Task HandleDel(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var username = _state.FindUser(nick);

        if (!_state.HasAccess(username))
        {
            await _messenger.SendToUser(nick, "You don't have access to DEL.", ct);
            return;
        }

        if (ctx.Args.Count < 1)
        {
            await _messenger.SendToUser(nick, "Try: DEL <char name>", ct);
            return;
        }

        if (!_state.Players.ContainsKey(ctx.Args[0]))
        {
            await _messenger.SendToUser(nick, $"No such account {ctx.Args[0]}.", ct);
            return;
        }

        _state.Players.Remove(ctx.Args[0]);
        await _messenger.SendToChannel($"Account {ctx.Args[0]} removed by {ctx.Sender.Hostmask}.", ct);
    }

    /// <summary>Handles the DELOLD command.</summary>
    public async Task HandleDelold(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var username = _state.FindUser(nick);

        if (!_state.HasAccess(username))
        {
            await _messenger.SendToUser(nick, "You don't have access to DELOLD.", ct);
            return;
        }

        if (ctx.Args.Count < 1 || !double.TryParse(ctx.Args[0], out var days))
        {
            await _messenger.SendToUser(nick, "Try: DELOLD <# of days>", ct);
            return;
        }

        var now = _state.Clock.Now;
        var cutoff = days * 86400;
        var toRemove = _state.Players
            .Where(kv => (now - kv.Value.LastLogin) > cutoff && !kv.Value.Online)
            .Select(kv => kv.Key)
            .ToList();

        foreach (var key in toRemove)
            _state.Players.Remove(key);

        await _messenger.SendToChannel($"{toRemove.Count} accounts not accessed in the last {ctx.Args[0]} days removed by {ctx.Sender.Hostmask}.", ct);
    }

    /// <summary>Handles the MKADMIN command.</summary>
    public async Task HandleMkadmin(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var username = _state.FindUser(nick);

        if (!_state.HasAccess(username) ||
            (_config.OwnerAddOnly && _config.Owner != username))
        {
            await _messenger.SendToUser(nick, "You don't have access to MKADMIN.", ct);
            return;
        }

        if (ctx.Args.Count < 1)
        {
            await _messenger.SendToUser(nick, "Try: MKADMIN <char name>", ct);
            return;
        }

        if (!_state.Players.ContainsKey(ctx.Args[0]))
        {
            await _messenger.SendToUser(nick, $"No such account {ctx.Args[0]}.", ct);
            return;
        }

        _state.Players[ctx.Args[0]].IsAdmin = true;
        await _messenger.SendToUser(nick, $"Account {ctx.Args[0]} is now a bot admin.", ct);
    }

    /// <summary>Handles the DELADMIN command.</summary>
    public async Task HandleDeladmin(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var username = _state.FindUser(nick);

        if (!_state.HasAccess(username) ||
            (_config.OwnerDelOnly && _config.Owner != username))
        {
            await _messenger.SendToUser(nick, "You don't have access to DELADMIN.", ct);
            return;
        }

        if (ctx.Args.Count < 1)
        {
            await _messenger.SendToUser(nick, "Try: DELADMIN <char name>", ct);
            return;
        }

        if (!_state.Players.ContainsKey(ctx.Args[0]))
        {
            await _messenger.SendToUser(nick, $"No such account {ctx.Args[0]}.", ct);
            return;
        }

        if (ctx.Args[0] == _config.Owner)
        {
            await _messenger.SendToUser(nick, "Cannot DELADMIN owner account.", ct);
            return;
        }

        _state.Players[ctx.Args[0]].IsAdmin = false;
        await _messenger.SendToUser(nick, $"Account {ctx.Args[0]} is no longer a bot admin.", ct);
    }

    /// <summary>Handles the HOG (Hand of God) command.</summary>
    public async Task HandleHog(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var username = _state.FindUser(nick);

        if (!_state.HasAccess(username))
        {
            await _messenger.SendToUser(nick, "You don't have access to HOG.", ct);
            return;
        }

        await _messenger.SendToChannel($"{nick} has summoned the Hand of God.", ct);
        await _events.HandOfGod(ct);
    }

    /// <summary>Handles the CHPASS command.</summary>
    public async Task HandleChpass(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var username = _state.FindUser(nick);

        if (!_state.HasAccess(username))
        {
            await _messenger.SendToUser(nick, "You don't have access to CHPASS.", ct);
            return;
        }

        if (ctx.Args.Count < 2)
        {
            await _messenger.SendToUser(nick, "Try: CHPASS <char name> <new pass>", ct);
            return;
        }

        if (!_state.Players.ContainsKey(ctx.Args[0]))
        {
            await _messenger.SendToUser(nick, $"No such username {ctx.Args[0]}.", ct);
            return;
        }

        _state.Players[ctx.Args[0]].Pass = _passwords.HashPassword(ctx.Args[1]);
        await _messenger.SendToUser(nick, $"Password for {ctx.Args[0]} changed.", ct);
    }

    /// <summary>Handles the CHUSER command.</summary>
    public async Task HandleChuser(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var username = _state.FindUser(nick);

        if (!_state.HasAccess(username))
        {
            await _messenger.SendToUser(nick, "You don't have access to CHUSER.", ct);
            return;
        }

        if (ctx.Args.Count < 2)
        {
            await _messenger.SendToUser(nick, "Try: CHUSER <char name> <new char name>", ct);
            return;
        }

        if (!_state.Players.ContainsKey(ctx.Args[0]))
        {
            await _messenger.SendToUser(nick, $"No such username {ctx.Args[0]}.", ct);
            return;
        }

        if (_state.Players.ContainsKey(ctx.Args[1]))
        {
            await _messenger.SendToUser(nick, $"Username {ctx.Args[1]} is already taken.", ct);
            return;
        }

        var player = _state.Players[ctx.Args[0]];
        _state.Players.Remove(ctx.Args[0]);
        player.Name = ctx.Args[1];
        _state.Players[ctx.Args[1]] = player;
        await _messenger.SendToUser(nick, $"Username for {ctx.Args[0]} changed to {ctx.Args[1]}.", ct);
    }

    /// <summary>Handles the CHCLASS command.</summary>
    public async Task HandleChclass(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var username = _state.FindUser(nick);

        if (!_state.HasAccess(username))
        {
            await _messenger.SendToUser(nick, "You don't have access to CHCLASS.", ct);
            return;
        }

        if (ctx.Args.Count < 2)
        {
            await _messenger.SendToUser(nick, "Try: CHCLASS <char name> <new char class>", ct);
            return;
        }

        if (!_state.Players.ContainsKey(ctx.Args[0]))
        {
            await _messenger.SendToUser(nick, $"No such username {ctx.Args[0]}.", ct);
            return;
        }

        var newClass = string.Join(" ", ctx.Args.Skip(1));
        _state.Players[ctx.Args[0]].Class = newClass;
        await _messenger.SendToUser(nick, $"Class for {ctx.Args[0]} changed to {newClass}.", ct);
    }

    /// <summary>Handles the PUSH command.</summary>
    public async Task HandlePush(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var username = _state.FindUser(nick);

        if (!_state.HasAccess(username))
        {
            await _messenger.SendToUser(nick, "You don't have access to PUSH.", ct);
            return;
        }

        if (ctx.Args.Count < 2 || !long.TryParse(ctx.Args[1], out var seconds))
        {
            await _messenger.SendToUser(nick, "Try: PUSH <char name> <seconds>", ct);
            return;
        }

        if (!_state.Players.TryGetValue(ctx.Args[0], out var player))
        {
            await _messenger.SendToUser(nick, $"No such username {ctx.Args[0]}.", ct);
            return;
        }

        if (seconds > player.Next)
        {
            await _messenger.SendToUser(nick, $"Time to level for {ctx.Args[0]} ({player.Next}s) is lower than {seconds}; setting TTL to 0.", ct);
            await _messenger.SendToChannel($"{nick} has pushed {ctx.Args[0]} {player.Next} seconds toward level {player.Level + 1}", ct);
            player.Next = 0;
        }
        else
        {
            player.Next -= seconds;
            await _messenger.SendToChannel($"{nick} has pushed {ctx.Args[0]} {seconds} seconds toward level {player.Level + 1}. {ctx.Args[0]} reaches next level in {DurationFormatter.Format(player.Next)}.", ct);
        }
    }

    /// <summary>Handles the PAUSE command.</summary>
    public async Task HandlePause(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var username = _state.FindUser(nick);

        if (!_state.HasAccess(username))
        {
            await _messenger.SendToUser(nick, "You do not have access to PAUSE.", ct);
            return;
        }

        _state.PauseMode = !_state.PauseMode;
        await _messenger.SendToUser(nick, $"PAUSE_MODE set to {(_state.PauseMode ? 1 : 0)}.", ct);
    }

    /// <summary>Handles the SILENT command.</summary>
    public async Task HandleSilent(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var username = _state.FindUser(nick);

        if (!_state.HasAccess(username))
        {
            await _messenger.SendToUser(nick, "You do not have access to SILENT.", ct);
            return;
        }

        if (ctx.Args.Count < 1 || !int.TryParse(ctx.Args[0], out var mode) || mode < 0 || mode > 3)
        {
            await _messenger.SendToUser(nick, "Try: SILENT <mode>", ct);
            return;
        }

        _state.SilentMode = (SilentModeFlags)mode;
        await _messenger.SendToUser(nick, $"SILENT_MODE set to {(int)_state.SilentMode}.", ct);
    }

    /// <summary>Handles the BACKUP command.</summary>
    public async Task HandleBackup(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var username = _state.FindUser(nick);

        if (!_state.HasAccess(username))
        {
            await _messenger.SendToUser(nick, "You do not have access to BACKUP.", ct);
            return;
        }

        var ts = _state.Clock.Now;
        DatabaseBackup.Backup(_config.DbFile, _config.ItemDbFile, ts);
        await _messenger.SendToUser(nick, $"{_config.DbFile} copied to .dbbackup/{_config.DbFile}{ts}", ct);
    }

    /// <summary>Handles the RELOADDB command.</summary>
    public async Task HandleReloaddb(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var username = _state.FindUser(nick);

        if (!_state.HasAccess(username))
        {
            await _messenger.SendToUser(nick, "You do not have access to RELOADDB.", ct);
            return;
        }

        if (!_state.PauseMode)
        {
            await _messenger.SendToUser(nick, "ERROR: Can only use LOADDB while in PAUSE mode.", ct);
            return;
        }

        _state.Players = _playerStore.Load();
        await _messenger.SendToUser(nick, $"Reread player database file; {_state.Players.Count} accounts loaded.", ct);
    }

    /// <summary>Handles the DIE command.</summary>
    public async Task HandleDie(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var username = _state.FindUser(nick);

        if (!_state.HasAccess(username))
        {
            await _messenger.SendToUser(nick, "You do not have access to DIE.", ct);
            return;
        }

        _playerStore.Save(_state.Players);
        await _bot.SendRawAsync(new IrcMessage("QUIT", [$"DIE from {ctx.Sender.Hostmask}"]), ct);
    }

    /// <summary>Handles the RESTART command.</summary>
    public async Task HandleRestart(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var username = _state.FindUser(nick);

        if (!_state.HasAccess(username))
        {
            await _messenger.SendToUser(nick, "You do not have access to RESTART.", ct);
            return;
        }

        _playerStore.Save(_state.Players);
        await _bot.SendRawAsync(new IrcMessage("QUIT", [$"RESTART from {ctx.Sender.Hostmask}"]), ct);
    }

    /// <summary>Handles the JUMP command.</summary>
    public async Task HandleJump(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var username = _state.FindUser(nick);

        if (!_state.HasAccess(username))
        {
            await _messenger.SendToUser(nick, "You do not have access to JUMP.", ct);
            return;
        }

        if (ctx.Args.Count < 1)
        {
            await _messenger.SendToUser(nick, "Try: JUMP <server[:port]>", ct);
            return;
        }

        _playerStore.Save(_state.Players);
        await _bot.SendRawAsync(new IrcMessage("QUIT", [$"JUMP to {ctx.Args[0]} from {ctx.Sender.Hostmask}"]), ct);
    }

    /// <summary>Handles the CLEARQ command.</summary>
    public async Task HandleClearq(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var username = _state.FindUser(nick);

        if (!_state.HasAccess(username))
        {
            await _messenger.SendToUser(nick, "You do not have access to CLEARQ.", ct);
            return;
        }

        await _bot.ClearOutboundQueueAsync(ct);
        await _messenger.SendToChannel($"Outgoing message queue cleared by {ctx.Sender.Hostmask}.", ct);
        await _messenger.SendToUser(nick, "Outgoing message queue cleared.", ct);
    }

    /// <summary>Handles the IRC command (raw IRC).</summary>
    public async Task HandleIrc(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var username = _state.FindUser(nick);

        if (!_state.HasAccess(username))
        {
            await _messenger.SendToUser(nick, "You do not have access loser.", ct);
            return;
        }

        await _messenger.SendToUser(nick, "Okay.", ct);
        var parts = ctx.ArgString.Split(' ', 2);
        var cmd = parts[0];
        var parms = parts.Length > 1 ? [parts[1]] : Array.Empty<string>();
        await _bot.SendRawAsync(new IrcMessage(cmd, parms), ct);
    }

    /// <summary>Handles the TOPIC command.</summary>
    public async Task HandleTopic(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var username = _state.FindUser(nick);

        if (!_state.HasAccess(username))
        {
            await _messenger.SendToUser(nick, "You do not have access loser.", ct);
            return;
        }

        await _messenger.SendToUser(nick, "Okay.", ct);

        var top = string.Join(" ",
            _state.Players
                .OrderByDescending(kv => kv.Value.Level)
                .ThenBy(kv => kv.Value.Next)
                .Take(3)
                .Select((kv, i) => $"#{i + 1}: {kv.Key}, lv. {kv.Value.Level} {kv.Value.Class};"));

        await _bot.SetTopicAsync(_config.BotChan, $"{ctx.ArgString} {top}", ct);
    }

    /// <summary>Handles the MOVE command.</summary>
    public async Task HandleMove(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var username = _state.FindUser(nick);

        if (!_state.HasAccess(username))
        {
            await _messenger.SendToUser(nick, "You do not have access loser.", ct);
            return;
        }

        if (ctx.Args.Count < 3 ||
            !int.TryParse(ctx.Args[1], out var x) ||
            !int.TryParse(ctx.Args[2], out var y))
        {
            await _messenger.SendToUser(nick, "Try: MOVE <char name> <x> <y>", ct);
            return;
        }

        if (!_state.Players.TryGetValue(ctx.Args[0], out var player))
        {
            await _messenger.SendToUser(nick, $"No such username {ctx.Args[0]}.", ct);
            return;
        }

        var oldX = player.X;
        var oldY = player.Y;
        player.X = x;
        player.Y = y;
        await _messenger.SendToUser(nick, $"{ctx.Args[0]} moved from [{oldX},{oldY}] to [{x},{y}].", ct);
    }

    /// <summary>Handles the PIT command (force two players to fight).</summary>
    public async Task HandlePit(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var username = _state.FindUser(nick);

        if (!_state.HasAccess(username))
        {
            await _messenger.SendToUser(nick, "You do not have access loser.", ct);
            return;
        }

        if (ctx.Args.Count < 2)
        {
            await _messenger.SendToUser(nick, "Try: PIT <char name 1> <char name 2>", ct);
            return;
        }

        if (!_state.Players.ContainsKey(ctx.Args[0]))
        {
            await _messenger.SendToUser(nick, $"No such username {ctx.Args[0]}.", ct);
            return;
        }

        if (!_state.Players.ContainsKey(ctx.Args[1]))
        {
            await _messenger.SendToUser(nick, $"No such username {ctx.Args[1]}.", ct);
            return;
        }

        await _combat.CollisionFight(ctx.Args[0], ctx.Args[1], ct);
    }

    /// <summary>Handles the FIGHT command (stub, always "not eligible").</summary>
    public async Task HandleFight(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;

        if (ctx.Args.Count < 1)
        {
            await _messenger.SendToUser(nick, "Try: FIGHT <Player>", ct);
            return;
        }

        if (!_state.Players.ContainsKey(ctx.Args[0]))
        {
            await _messenger.SendToUser(nick, $"No such username {ctx.Args[0]}.", ct);
            return;
        }

        await _messenger.SendToUser(nick, "You are not eligible to use FIGHT.", ct);
    }

    /// <summary>Handles the TELEPORT command (stub, always "not eligible").</summary>
    public async Task HandleTeleport(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;

        if (ctx.Args.Count < 2 ||
            !int.TryParse(ctx.Args[0], out _) ||
            !int.TryParse(ctx.Args[1], out _))
        {
            await _messenger.SendToUser(nick, "Try: TELEPORT <x> <y>", ct);
            return;
        }

        await _messenger.SendToUser(nick, "You are not eligible to use TELEPORT.", ct);
    }

    /// <summary>Handles the REHASH command.</summary>
    public async Task HandleRehash(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var username = _state.FindUser(nick);

        if (!_state.HasAccess(username))
        {
            await _messenger.SendToUser(nick, "You don't have access to REHASH.", ct);
            return;
        }

        _onRehash?.Invoke();
        await _messenger.SendToUser(nick, "Reread config file.", ct);
    }
}
