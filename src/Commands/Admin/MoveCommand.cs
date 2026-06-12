using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Commands.Admin;

/// <summary>Handles the MOVE command.</summary>
public sealed class MoveCommand
{
    private readonly GameState _state;
    private readonly IChannelMessenger _messenger;

    /// <summary>Creates a new instance.</summary>
    public MoveCommand(GameState state, IChannelMessenger messenger)
    {
        _state = state;
        _messenger = messenger;
    }

    /// <summary>Executes the MOVE command.</summary>
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        if (!(_state.Players.FindByNick(nick)?.IsAdmin ?? false))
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

        if (_state.Players[ctx.Args[0]] is not { } player)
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
}
