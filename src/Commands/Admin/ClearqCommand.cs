using Marv.Core.Platform;
using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Commands.Admin;

/// <summary>Handles the CLEARQ command.</summary>
public sealed class ClearqCommand
{
    private readonly GameState _state;
    private readonly IBot _bot;
    private readonly IChannelMessenger _messenger;

    /// <summary>Creates a new instance.</summary>
    public ClearqCommand(GameState state, IBot bot, IChannelMessenger messenger)
    {
        _state = state;
        _bot = bot;
        _messenger = messenger;
    }

    /// <summary>Executes the CLEARQ command.</summary>
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        if (!(_state.Players.FindByNick(nick)?.IsAdmin ?? false))
        {
            await _messenger.SendToUser(nick, "You do not have access to CLEARQ.", ct);
            return;
        }

        await _bot.ClearOutboundQueueAsync(ct);
        await _messenger.SendToChannel($"Outgoing message queue cleared by {ctx.Sender.Hostmask}.", ct);
        await _messenger.SendToUser(nick, "Outgoing message queue cleared.", ct);
    }
}
