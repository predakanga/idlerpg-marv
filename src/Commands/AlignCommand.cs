using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Commands;

/// <summary>Handles the ALIGN command.</summary>
[HandlerGroup]
public sealed class AlignCommand
{
    private readonly PlayerRepository _players;
    private readonly IChannelMessenger _messenger;

    /// <summary>Creates a new instance.</summary>
    public AlignCommand(PlayerRepository players, IChannelMessenger messenger)
    {
        _players = players;
        _messenger = messenger;
    }

    /// <summary>Executes the ALIGN command.</summary>
    [OnCommand("align", Prefix = "", DirectOnly = true)]
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var player = _players.FindByNick(nick);

        if (player is null)
        {
            await _messenger.SendToUser(nick, "You are not logged in.", ct);
            return;
        }

        if (ctx.Args.Count < 1 ||
            ctx.Args[0].ToLowerInvariant() is not ("good" or "neutral" or "evil"))
        {
            await _messenger.SendToUser(nick, "Try: ALIGN <good|neutral|evil>", ct);
            return;
        }

        var alignment = AlignmentExtensions.ParseAlignment(ctx.Args[0]);
        player.Alignment = alignment;

        await _messenger.SendToChannel($"{player.Name} has changed alignment to: {alignment.ToDisplayName()}.", ct);
        await _messenger.SendToUser(nick, $"Your alignment was changed to {alignment.ToDisplayName()}.", ct);
    }
}
