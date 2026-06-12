using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Services;
using Microsoft.Extensions.Options;

namespace Marv.Plugins.IdleRpg.Commands.Admin;

/// <summary>Handles the REHASH command.</summary>
[HandlerGroup]
public sealed class RehashCommand
{
    private readonly PlayerRepository _players;
    private readonly IChannelMessenger _messenger;
    private readonly IdleRpgConfig _config;
    private readonly IOptionsMonitor<IdleRpgConfig> _configMonitor;

    /// <summary>Creates a new instance.</summary>
    public RehashCommand(PlayerRepository players, IChannelMessenger messenger, IdleRpgConfig config, IOptionsMonitor<IdleRpgConfig> configMonitor)
    {
        _players = players;
        _messenger = messenger;
        _config = config;
        _configMonitor = configMonitor;
    }

    /// <summary>Executes the REHASH command.</summary>
    [OnCommand("rehash", Prefix = "", DirectOnly = true)]
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        if (!(_players.FindByNick(nick)?.IsAdmin ?? false))
        {
            await _messenger.SendToUser(nick, "You don't have access to REHASH.", ct);
            return;
        }

        _config.CopyFrom(_configMonitor.CurrentValue);
        await _messenger.SendToUser(nick, "Reread config file.", ct);
    }
}
