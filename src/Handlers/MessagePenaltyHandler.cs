using Marv.Core.Events;
using Marv.Core.Platform;
using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Handlers;

/// <summary>
/// Penalizes online players who speak in the game channel (PRIVMSG or NOTICE).
/// Also handles advertisement-ban for URLs posted within 90s of joining.
/// </summary>
[HandlerGroup]
public sealed class MessagePenaltyHandler
{
    private readonly PlayerRepository _players;
    private readonly IGameClock _clock;
    private readonly IdleRpgConfig _config;
    private readonly IBot _bot;
    private readonly PenaltyCalculator _penaltyCalc;
    private readonly ChannelTracker _channelTracker;

    /// <summary>Creates a new message penalty handler.</summary>
    public MessagePenaltyHandler(PlayerRepository players, IGameClock clock, IdleRpgConfig config, IBot bot, PenaltyCalculator penaltyCalc, ChannelTracker channelTracker)
    {
        _players = players;
        _clock = clock;
        _config = config;
        _bot = bot;
        _penaltyCalc = penaltyCalc;
        _channelTracker = channelTracker;
    }

    /// <summary>Handles a channel PRIVMSG.</summary>
    [OnEvent]
    public async Task HandleChannelMessage(MessageEvent evt, CancellationToken ct)
    {
        if (evt.IsDirect) return;
        var nick = evt.Sender.Nick;

        // Advertisement ban: kick+ban if URL posted within 90s of joining
        var joinTime = _channelTracker.GetJoinTime(nick);
        if (_config.AdvertBan &&
            joinTime is not null &&
            _clock.Now - joinTime.Value < 90 &&
            ContainsUrl(evt.Text) &&
            !IsWhitelistedUrl(evt.Text))
        {
            var banMask = $"*!*@{GetHost(evt.Sender.Hostmask)}";
            await _bot.KickAsync(_config.BotChan, nick, "No advertising.", ct);
            await _bot.SetModeAsync(_config.BotChan, "+b", banMask, ct);
            _channelTracker.AddBan(banMask);
            return;
        }

        await ApplyMessagePenalty(nick, evt.Text.Length, "privmsg", ct);
    }

    /// <summary>Handles a channel NOTICE.</summary>
    [OnEvent]
    public async Task HandleChannelNotice(NoticeEvent evt, CancellationToken ct)
    {
        if (evt.IsDirect) return;
        await ApplyMessagePenalty(evt.Sender.Nick, evt.Text.Length, "notice", ct);
    }

    private async Task ApplyMessagePenalty(string nick, int messageLength, string penaltyType, CancellationToken ct)
    {
        var player = _players.FindByNick(nick);
        if (player is null) return;

        var pen = _penaltyCalc.CalculatePenalty(PenaltyType.Message, player.Level, messageLength);
        player.PenMesg += pen;
        player.Next += pen;
        await _bot.SendNoticeAsync(nick, $"Penalty of {DurationFormatter.Format(pen)} added to your timer for {penaltyType}.", ct);
    }

    private bool IsWhitelistedUrl(string text) =>
        _config.OkUrl.Any(ok => text.Contains(ok, StringComparison.OrdinalIgnoreCase));

    private static bool ContainsUrl(string text) =>
        text.Contains("http://", StringComparison.OrdinalIgnoreCase) ||
        text.Contains("https://", StringComparison.OrdinalIgnoreCase) ||
        text.Contains("www.", StringComparison.OrdinalIgnoreCase);

    private static string GetHost(string hostmask)
    {
        var atIndex = hostmask.IndexOf('@');
        return atIndex >= 0 ? hostmask[(atIndex + 1)..] : hostmask;
    }
}
