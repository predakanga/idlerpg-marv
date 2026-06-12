using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Commands.Admin;

/// <summary>Handles the TELEPORT command (stub, always "not eligible").</summary>
[HandlerGroup]
public sealed class TeleportCommand
{
    private readonly PlayerRepository _players;
    private readonly IChannelMessenger _messenger;

    /// <summary>Creates a new instance.</summary>
    public TeleportCommand(PlayerRepository players, IChannelMessenger messenger)
    {
        _players = players;
        _messenger = messenger;
    }

    /// <summary>Executes the TELEPORT command.</summary>
    [OnCommand("teleport", Prefix = "", DirectOnly = true)]
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;

        if (ctx.Args.Count < 2 ||
            !int.TryParse(ctx.Args[0], out _) ||
            !int.TryParse(ctx.Args[1], out _))
        {
            await _messenger.SendToUser(nick, "Try: TELEPORT <x> <y>", ct);
            return;
        }

        await _messenger.SendToUser(nick, "You are not eligible to use TELEPORT.", ct);
    }
}
