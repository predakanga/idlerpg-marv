using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Commands.Admin;

/// <summary>Handles the SILENT command.</summary>
[HandlerGroup]
public sealed class SilentCommand
{
    private readonly PlayerRepository _players;
    private readonly IdleRpgConfig _config;
    private readonly IChannelMessenger _messenger;

    /// <summary>Creates a new instance.</summary>
    public SilentCommand(PlayerRepository players, IdleRpgConfig config, IChannelMessenger messenger)
    {
        _players = players;
        _config = config;
        _messenger = messenger;
    }

    /// <summary>Executes the SILENT command.</summary>
    [OnCommand("silent", Prefix = "", DirectOnly = true)]
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        if (!(_players.FindByNick(nick)?.IsAdmin ?? false))
        {
            await _messenger.SendToUser(nick, "You do not have access to SILENT.", ct);
            return;
        }

        if (ctx.Args.Count < 1 || !int.TryParse(ctx.Args[0], out var mode) || mode < 0 || mode > 3)
        {
            await _messenger.SendToUser(nick, "Try: SILENT <mode>", ct);
            return;
        }

        _config.SilentMode = (SilentModeFlags)mode;
        await _messenger.SendToUser(nick, $"SILENT_MODE set to {(int)_config.SilentMode}.", ct);
    }
}
