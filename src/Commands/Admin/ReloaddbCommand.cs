using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Persistence;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Commands.Admin;

/// <summary>Handles the RELOADDB command.</summary>
public sealed class ReloaddbCommand
{
    private readonly GameState _state;
    private readonly IPlayerStore _playerStore;
    private readonly IChannelMessenger _messenger;

    /// <summary>Creates a new instance.</summary>
    public ReloaddbCommand(GameState state, IPlayerStore playerStore, IChannelMessenger messenger)
    {
        _state = state;
        _playerStore = playerStore;
        _messenger = messenger;
    }

    /// <summary>Executes the RELOADDB command.</summary>
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        if (!(_state.Players.FindByNick(nick)?.IsAdmin ?? false))
        {
            await _messenger.SendToUser(nick, "You do not have access to RELOADDB.", ct);
            return;
        }

        if (!_state.PauseMode)
        {
            await _messenger.SendToUser(nick, "ERROR: Can only use LOADDB while in PAUSE mode.", ct);
            return;
        }

        _state.Players.ReplaceAll(_playerStore.Load());
        await _messenger.SendToUser(nick, $"Reread player database file; {_state.Players.Count} accounts loaded.", ct);
    }
}
