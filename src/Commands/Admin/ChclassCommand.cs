using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Commands.Admin;

/// <summary>Handles the CHCLASS command.</summary>
public sealed class ChclassCommand
{
    private readonly GameState _state;
    private readonly IChannelMessenger _messenger;

    /// <summary>Creates a new instance.</summary>
    public ChclassCommand(GameState state, IChannelMessenger messenger)
    {
        _state = state;
        _messenger = messenger;
    }

    /// <summary>Executes the CHCLASS command.</summary>
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        if (!(_state.Players.FindByNick(nick)?.IsAdmin ?? false))
        {
            await _messenger.SendToUser(nick, "You don't have access to CHCLASS.", ct);
            return;
        }

        if (ctx.Args.Count < 2)
        {
            await _messenger.SendToUser(nick, "Try: CHCLASS <char name> <new char class>", ct);
            return;
        }

        if (_state.Players[ctx.Args[0]] is not { } target)
        {
            await _messenger.SendToUser(nick, $"No such username {ctx.Args[0]}.", ct);
            return;
        }

        var newClass = string.Join(" ", ctx.Args.Skip(1));
        target.Class = newClass;
        await _messenger.SendToUser(nick, $"Class for {ctx.Args[0]} changed to {newClass}.", ct);
    }
}
