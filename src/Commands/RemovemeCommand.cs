using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Commands;

/// <summary>Handles the REMOVEME command.</summary>
public sealed class RemovemeCommand
{
    private readonly GameState _state;
    private readonly IChannelMessenger _messenger;

    /// <summary>Creates a new instance.</summary>
    public RemovemeCommand(GameState state, IChannelMessenger messenger)
    {
        _state = state;
        _messenger = messenger;
    }

    /// <summary>Executes the REMOVEME command.</summary>
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var player = _state.Players.FindByNick(nick);

        if (player is null)
        {
            await _messenger.SendToUser(nick, "You are not logged in.", ct);
            return;
        }

        await _messenger.SendToUser(nick, $"Account {player.Name} removed.", ct);
        await _messenger.SendToChannel($"{ctx.Sender.Hostmask} removed his account, {player.Name}, the {player.Class}.", ct);
        _state.Players.Remove(player.Name);
    }
}
