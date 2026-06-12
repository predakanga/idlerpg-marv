using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Persistence;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Commands.Admin;

/// <summary>Handles the RELOADDB command.</summary>
[HandlerGroup]
public sealed class ReloaddbCommand
{
    private readonly PlayerRepository _players;
    private readonly IdleRpgConfig _config;
    private readonly IPlayerStore _playerStore;
    private readonly IChannelMessenger _messenger;

    /// <summary>Creates a new instance.</summary>
    public ReloaddbCommand(PlayerRepository players, IdleRpgConfig config, IPlayerStore playerStore, IChannelMessenger messenger)
    {
        _players = players;
        _config = config;
        _playerStore = playerStore;
        _messenger = messenger;
    }

    /// <summary>Executes the RELOADDB command.</summary>
    [OnCommand("reloaddb", Prefix = "", DirectOnly = true)]
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        if (!(_players.FindByNick(nick)?.IsAdmin ?? false))
        {
            await _messenger.SendToUser(nick, "You do not have access to RELOADDB.", ct);
            return;
        }

        if (!_config.PauseMode)
        {
            await _messenger.SendToUser(nick, "ERROR: Can only use LOADDB while in PAUSE mode.", ct);
            return;
        }

        _players.ReplaceAll(_playerStore.Load());
        await _messenger.SendToUser(nick, $"Reread player database file; {_players.Count} accounts loaded.", ct);
    }
}
