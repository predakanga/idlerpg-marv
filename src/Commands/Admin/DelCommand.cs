using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Commands.Admin;

/// <summary>Handles the DEL command.</summary>
[HandlerGroup]
public sealed class DelCommand
{
    private readonly PlayerRepository _players;
    private readonly IChannelMessenger _messenger;

    /// <summary>Creates a new instance.</summary>
    public DelCommand(PlayerRepository players, IChannelMessenger messenger)
    {
        _players = players;
        _messenger = messenger;
    }

    /// <summary>Executes the DEL command.</summary>
    [OnCommand("del", Prefix = "", DirectOnly = true)]
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        if (!(_players.FindByNick(nick)?.IsAdmin ?? false))
        {
            await _messenger.SendToUser(nick, "You don't have access to DEL.", ct);
            return;
        }

        if (ctx.Args.Count < 1)
        {
            await _messenger.SendToUser(nick, "Try: DEL <char name>", ct);
            return;
        }

        if (_players[ctx.Args[0]] is null)
        {
            await _messenger.SendToUser(nick, $"No such account {ctx.Args[0]}.", ct);
            return;
        }

        _players.Remove(ctx.Args[0]);
        await _messenger.SendToChannel($"Account {ctx.Args[0]} removed by {ctx.Sender.Hostmask}.", ct);
    }
}
