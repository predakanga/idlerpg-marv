using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Commands.Admin;

/// <summary>Handles the CHUSER command.</summary>
[HandlerGroup]
public sealed class ChuserCommand
{
    private readonly PlayerRepository _players;
    private readonly IChannelMessenger _messenger;

    /// <summary>Creates a new instance.</summary>
    public ChuserCommand(PlayerRepository players, IChannelMessenger messenger)
    {
        _players = players;
        _messenger = messenger;
    }

    /// <summary>Executes the CHUSER command.</summary>
    [OnCommand("chuser", Prefix = "", DirectOnly = true)]
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        if (!(_players.FindByNick(nick)?.IsAdmin ?? false))
        {
            await _messenger.SendToUser(nick, "You don't have access to CHUSER.", ct);
            return;
        }

        if (ctx.Args.Count < 2)
        {
            await _messenger.SendToUser(nick, "Try: CHUSER <char name> <new char name>", ct);
            return;
        }

        if (_players[ctx.Args[0]] is not { } player)
        {
            await _messenger.SendToUser(nick, $"No such username {ctx.Args[0]}.", ct);
            return;
        }

        if (_players[ctx.Args[1]] is not null)
        {
            await _messenger.SendToUser(nick, $"Username {ctx.Args[1]} is already taken.", ct);
            return;
        }

        _players.Remove(ctx.Args[0]);
        player.Name = ctx.Args[1];
        _players.Add(player);
        await _messenger.SendToUser(nick, $"Username for {ctx.Args[0]} changed to {ctx.Args[1]}.", ct);
    }
}
