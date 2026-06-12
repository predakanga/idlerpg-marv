using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Commands.Admin;

/// <summary>Handles the DEL command.</summary>
public sealed class DelCommand
{
    private readonly GameState _state;
    private readonly IChannelMessenger _messenger;

    /// <summary>Creates a new instance.</summary>
    public DelCommand(GameState state, IChannelMessenger messenger)
    {
        _state = state;
        _messenger = messenger;
    }

    /// <summary>Executes the DEL command.</summary>
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        if (!(_state.Players.FindByNick(nick)?.IsAdmin ?? false))
        {
            await _messenger.SendToUser(nick, "You don't have access to DEL.", ct);
            return;
        }

        if (ctx.Args.Count < 1)
        {
            await _messenger.SendToUser(nick, "Try: DEL <char name>", ct);
            return;
        }

        if (_state.Players[ctx.Args[0]] is null)
        {
            await _messenger.SendToUser(nick, $"No such account {ctx.Args[0]}.", ct);
            return;
        }

        _state.Players.Remove(ctx.Args[0]);
        await _messenger.SendToChannel($"Account {ctx.Args[0]} removed by {ctx.Sender.Hostmask}.", ct);
    }
}
