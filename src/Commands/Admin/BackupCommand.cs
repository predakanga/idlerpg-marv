using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Persistence;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Commands.Admin;

/// <summary>Handles the BACKUP command.</summary>
[HandlerGroup]
public sealed class BackupCommand
{
    private readonly PlayerRepository _players;
    private readonly IGameClock _clock;
    private readonly IdleRpgConfig _config;
    private readonly IChannelMessenger _messenger;

    /// <summary>Creates a new instance.</summary>
    public BackupCommand(PlayerRepository players, IGameClock clock, IdleRpgConfig config, IChannelMessenger messenger)
    {
        _players = players;
        _clock = clock;
        _config = config;
        _messenger = messenger;
    }

    /// <summary>Executes the BACKUP command.</summary>
    [OnCommand("backup", Prefix = "", DirectOnly = true)]
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        if (!(_players.FindByNick(nick)?.IsAdmin ?? false))
        {
            await _messenger.SendToUser(nick, "You do not have access to BACKUP.", ct);
            return;
        }

        var ts = _clock.Now;
        DatabaseBackup.Backup(_config.DbFile, _config.ItemDbFile, ts);
        await _messenger.SendToUser(nick, $"{_config.DbFile} copied to .dbbackup/{_config.DbFile}{ts}", ct);
    }
}
