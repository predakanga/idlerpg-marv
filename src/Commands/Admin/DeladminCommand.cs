using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Commands.Admin;

/// <summary>Handles the DELADMIN command.</summary>
[HandlerGroup]
public sealed class DeladminCommand
{
    private readonly PlayerRepository _players;
    private readonly IdleRpgConfig _config;
    private readonly IChannelMessenger _messenger;

    /// <summary>Creates a new instance.</summary>
    public DeladminCommand(PlayerRepository players, IdleRpgConfig config, IChannelMessenger messenger)
    {
        _players = players;
        _config = config;
        _messenger = messenger;
    }

    /// <summary>Executes the DELADMIN command.</summary>
    [OnCommand("deladmin", Prefix = "", DirectOnly = true)]
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var caller = _players.FindByNick(nick);

        if (!(caller?.IsAdmin ?? false) ||
            (_config.OwnerDelOnly && _config.Owner != caller?.Name))
        {
            await _messenger.SendToUser(nick, "You don't have access to DELADMIN.", ct);
            return;
        }

        if (ctx.Args.Count < 1)
        {
            await _messenger.SendToUser(nick, "Try: DELADMIN <char name>", ct);
            return;
        }

        if (_players[ctx.Args[0]] is not { } target)
        {
            await _messenger.SendToUser(nick, $"No such account {ctx.Args[0]}.", ct);
            return;
        }

        if (ctx.Args[0] == _config.Owner)
        {
            await _messenger.SendToUser(nick, "Cannot DELADMIN owner account.", ct);
            return;
        }

        target.IsAdmin = false;
        await _messenger.SendToUser(nick, $"Account {ctx.Args[0]} is no longer a bot admin.", ct);
    }
}
