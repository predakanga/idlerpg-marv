using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Commands.Admin;

/// <summary>Handles the MKADMIN command.</summary>
public sealed class MkadminCommand
{
    private readonly GameState _state;
    private readonly IdleRpgConfig _config;
    private readonly IChannelMessenger _messenger;

    /// <summary>Creates a new instance.</summary>
    public MkadminCommand(GameState state, IdleRpgConfig config, IChannelMessenger messenger)
    {
        _state = state;
        _config = config;
        _messenger = messenger;
    }

    /// <summary>Executes the MKADMIN command.</summary>
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var caller = _state.Players.FindByNick(nick);

        if (!(caller?.IsAdmin ?? false) ||
            (_config.OwnerAddOnly && _config.Owner != caller?.Name))
        {
            await _messenger.SendToUser(nick, "You don't have access to MKADMIN.", ct);
            return;
        }

        if (ctx.Args.Count < 1)
        {
            await _messenger.SendToUser(nick, "Try: MKADMIN <char name>", ct);
            return;
        }

        if (_state.Players[ctx.Args[0]] is not { } target)
        {
            await _messenger.SendToUser(nick, $"No such account {ctx.Args[0]}.", ct);
            return;
        }

        target.IsAdmin = true;
        await _messenger.SendToUser(nick, $"Account {ctx.Args[0]} is now a bot admin.", ct);
    }
}
