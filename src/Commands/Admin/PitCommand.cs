using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Commands.Admin;

/// <summary>Handles the PIT command (force two players to fight).</summary>
[HandlerGroup]
public sealed class PitCommand
{
    private readonly PlayerRepository _players;
    private readonly CombatEngine _combat;
    private readonly IChannelMessenger _messenger;

    /// <summary>Creates a new instance.</summary>
    public PitCommand(PlayerRepository players, CombatEngine combat, IChannelMessenger messenger)
    {
        _players = players;
        _combat = combat;
        _messenger = messenger;
    }

    /// <summary>Executes the PIT command.</summary>
    [OnCommand("pit", Prefix = "", DirectOnly = true)]
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        if (!(_players.FindByNick(nick)?.IsAdmin ?? false))
        {
            await _messenger.SendToUser(nick, "You do not have access loser.", ct);
            return;
        }

        if (ctx.Args.Count < 2)
        {
            await _messenger.SendToUser(nick, "Try: PIT <char name 1> <char name 2>", ct);
            return;
        }

        if (_players[ctx.Args[0]] is null)
        {
            await _messenger.SendToUser(nick, $"No such username {ctx.Args[0]}.", ct);
            return;
        }

        if (_players[ctx.Args[1]] is null)
        {
            await _messenger.SendToUser(nick, $"No such username {ctx.Args[1]}.", ct);
            return;
        }

        await _combat.CollisionFight(ctx.Args[0], ctx.Args[1], ct);
    }
}
