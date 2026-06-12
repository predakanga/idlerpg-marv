using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Commands.Admin;

/// <summary>Handles the CHCLASS command.</summary>
[HandlerGroup]
public sealed class ChclassCommand
{
    private readonly PlayerRepository _players;
    private readonly IChannelMessenger _messenger;

    /// <summary>Creates a new instance.</summary>
    public ChclassCommand(PlayerRepository players, IChannelMessenger messenger)
    {
        _players = players;
        _messenger = messenger;
    }

    /// <summary>Executes the CHCLASS command.</summary>
    [OnCommand("chclass", Prefix = "", DirectOnly = true)]
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        if (!(_players.FindByNick(nick)?.IsAdmin ?? false))
        {
            await _messenger.SendToUser(nick, "You don't have access to CHCLASS.", ct);
            return;
        }

        if (ctx.Args.Count < 2)
        {
            await _messenger.SendToUser(nick, "Try: CHCLASS <char name> <new char class>", ct);
            return;
        }

        if (_players[ctx.Args[0]] is not { } target)
        {
            await _messenger.SendToUser(nick, $"No such username {ctx.Args[0]}.", ct);
            return;
        }

        var newClass = string.Join(" ", ctx.Args.Skip(1));
        target.Class = newClass;
        await _messenger.SendToUser(nick, $"Class for {ctx.Args[0]} changed to {newClass}.", ct);
    }
}
