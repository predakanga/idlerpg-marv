using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Commands.Admin;

/// <summary>Handles the PAUSE command.</summary>
[HandlerGroup]
public sealed class PauseCommand
{
    private readonly PlayerRepository _players;
    private readonly IdleRpgConfig _config;
    private readonly IChannelMessenger _messenger;

    /// <summary>Creates a new instance.</summary>
    public PauseCommand(PlayerRepository players, IdleRpgConfig config, IChannelMessenger messenger)
    {
        _players = players;
        _config = config;
        _messenger = messenger;
    }

    /// <summary>Executes the PAUSE command.</summary>
    [OnCommand("pause", Prefix = "", DirectOnly = true)]
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        if (!(_players.FindByNick(nick)?.IsAdmin ?? false))
        {
            await _messenger.SendToUser(nick, "You do not have access to PAUSE.", ct);
            return;
        }

        _config.PauseMode = !_config.PauseMode;
        await _messenger.SendToUser(nick, $"PAUSE_MODE set to {(_config.PauseMode ? 1 : 0)}.", ct);
    }
}
