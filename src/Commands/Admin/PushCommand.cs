using Marv.Plugins.IdleRpg.Engine;
using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Commands.Admin;

/// <summary>Handles the PUSH command.</summary>
[HandlerGroup]
public sealed class PushCommand
{
    private readonly PlayerRepository _players;
    private readonly IChannelMessenger _messenger;

    /// <summary>Creates a new instance.</summary>
    public PushCommand(PlayerRepository players, IChannelMessenger messenger)
    {
        _players = players;
        _messenger = messenger;
    }

    /// <summary>Executes the PUSH command.</summary>
    [OnCommand("push", Prefix = "", DirectOnly = true)]
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        if (!(_players.FindByNick(nick)?.IsAdmin ?? false))
        {
            await _messenger.SendToUser(nick, "You don't have access to PUSH.", ct);
            return;
        }

        if (ctx.Args.Count < 2 || !long.TryParse(ctx.Args[1], out var seconds))
        {
            await _messenger.SendToUser(nick, "Try: PUSH <char name> <seconds>", ct);
            return;
        }

        if (_players[ctx.Args[0]] is not { } player)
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
}
