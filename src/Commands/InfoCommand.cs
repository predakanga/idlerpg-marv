using Marv.Plugins.IdleRpg.Engine;
using Marv.Core.Platform;
using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Commands;

/// <summary>Handles the INFO command.</summary>
public sealed class InfoCommand
{
    private readonly PlayerRepository _players;
    private readonly RegisterCommand _registerCommand;
    private readonly IdleRpgConfig _config;
    private readonly IBot _bot;
    private readonly IChannelMessenger _messenger;

    /// <summary>Creates a new instance.</summary>
    public InfoCommand(PlayerRepository players, RegisterCommand registerCommand, IdleRpgConfig config, IBot bot, IChannelMessenger messenger)
    {
        _players = players;
        _registerCommand = registerCommand;
        _config = config;
        _bot = bot;
        _messenger = messenger;
    }

    /// <summary>Executes the INFO command.</summary>
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        var nick = ctx.Sender.Nick;
        var isAdmin = _players.FindByNick(nick)?.IsAdmin ?? false;

        if (!isAdmin && _config.AllowUserInfo)
        {
            var admins = string.Join(", ",
                _players.OnlinePlayers
                    .Where(p => p.IsAdmin)
                    .Select(p => p.Nick));

            await _messenger.SendToUser(nick, $"IRPG bot v3.3 by jotun, http://idlerpg.net/. Admins online: {admins}.", ct);
        }
        else if (!isAdmin)
        {
            await _messenger.SendToUser(nick, "You do not have access to INFO.", ct);
        }
        else
        {
            var onlineCount = _players.OnlineCount;
            var totalCount = _players.Count;
            var admins = string.Join(", ",
                _players.OnlinePlayers
                    .Where(p => p.IsAdmin)
                    .Select(p => p.Nick));

            var stats = _bot.Statistics;
            var queueSize = _bot.OutboundQueueCount;
            var uptime = DurationFormatter.Format((long)stats.Uptime.TotalSeconds);

            await _messenger.SendToUser(nick,
                $"{onlineCount} IRPG users online of {totalCount} total users. " +
                $"{_registerCommand.Registrations} accounts created since startup. " +
                $"PAUSE_MODE is {(_config.PauseMode ? 1 : 0)}, SILENT_MODE is {(int)_config.SilentMode}. " +
                $"Admins online: {admins}. " +
                $"Outgoing queue: {queueSize}. " +
                $"Bytes sent/received: {stats.BytesSent}/{stats.BytesReceived}. " +
                $"Uptime: {uptime}.", ct);
        }
    }
}
