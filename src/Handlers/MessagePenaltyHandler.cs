using Marv.Core.Events;
using Marv.Core.Platform;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Models;

namespace Marv.Plugins.IdleRpg.Handlers;

/// <summary>
/// Penalizes online players who speak in the game channel (PRIVMSG or NOTICE).
/// Also handles advertisement-ban for URLs posted within 90s of joining.
/// </summary>
public sealed class MessagePenaltyHandler
{
    private readonly GameState _state;
    private readonly IdleRpgConfig _config;
    private readonly IBot _bot;

    /// <summary>Creates a new message penalty handler.</summary>
    public MessagePenaltyHandler(GameState state, IdleRpgConfig config, IBot bot)
    {
        _state = state;
        _config = config;
        _bot = bot;
    }

    /// <summary>Handles a channel PRIVMSG.</summary>
    public async Task HandleChannelMessage(MessageEvent evt, CancellationToken ct)
    {
        if (evt.IsDirect) return;
        var nick = evt.Sender.Nick;

        // Advertisement ban: kick+ban if URL posted within 90s of joining
        if (_config.AdvertBan &&
            _state.OnChan.TryGetValue(nick, out var joinTime) &&
            _state.Clock.Now - joinTime < 90 &&
            ContainsUrl(evt.Text) &&
            !IsWhitelistedUrl(evt.Text))
        {
            var banMask = $"*!*@{GetHost(evt.Sender.Hostmask)}";
            await _bot.KickAsync(_config.BotChan, nick, "No advertising.", ct);
            await _bot.SetModeAsync(_config.BotChan, "+b", banMask, ct);
            _state.Bans.Add(banMask);
            return;
        }

        await ApplyMessagePenalty(nick, evt.Text.Length, "privmsg", ct);
    }

    /// <summary>Handles a channel NOTICE.</summary>
    public async Task HandleChannelNotice(NoticeEvent evt, CancellationToken ct)
    {
        if (evt.IsDirect) return;
        await ApplyMessagePenalty(evt.Sender.Nick, evt.Text.Length, "notice", ct);
    }

    private async Task ApplyMessagePenalty(string nick, int messageLength, string penaltyType, CancellationToken ct)
    {
        var username = _state.FindUser(nick);
        if (username is null) return;

        var player = _state.Players[username];
        var pen = _state.PenaltyEngine.ApplyPenalty(player, PenaltyType.Message, messageLength);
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
