using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Commands.Admin;

/// <summary>Handles the FIGHT command (stub, always "not eligible").</summary>
[HandlerGroup]
public sealed class FightCommand
{
    private readonly PlayerRepository _players;
    private readonly IChannelMessenger _messenger;

    /// <summary>Creates a new instance.</summary>
    public FightCommand(PlayerRepository players, IChannelMessenger messenger)
    {
        _players = players;
        _messenger = messenger;
    }

    /// <summary>Executes the FIGHT command.</summary>
    [OnCommand("fight", Prefix = "", DirectOnly = true)]
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;

        if (ctx.Args.Count < 1)
        {
            await _messenger.SendToUser(nick, "Try: FIGHT <Player>", ct);
            return;
        }

        if (_players[ctx.Args[0]] is null)
        {
            await _messenger.SendToUser(nick, $"No such username {ctx.Args[0]}.", ct);
            return;
        }

        await _messenger.SendToUser(nick, "You are not eligible to use FIGHT.", ct);
    }
}
