using Marv.Core.Platform;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Models;

namespace Marv.Plugins.IdleRpg.Services;

/// <summary>Production implementation of <see cref="IChannelMessenger"/>.</summary>
public sealed class ChannelMessenger : IChannelMessenger
{
    private readonly IBot _bot;
    private readonly IdleRpgConfig _config;
    private readonly ModifierLog _modLog;
    private readonly GameState _state;

    /// <summary>Creates a new channel messenger.</summary>
    public ChannelMessenger(IBot bot, IdleRpgConfig config, ModifierLog modLog, GameState state)
    {
        _bot = bot;
        _config = config;
        _modLog = modLog;
        _state = state;
    }

    /// <inheritdoc />
    public Task SendToChannel(string text, CancellationToken ct) =>
        _state.SilentMode.HasFlag(SilentModeFlags.Channel)
            ? Task.CompletedTask
            : _bot.SendMessageAsync(_config.BotChan, text, ct);

    /// <inheritdoc />
    public Task SendToUser(string nick, string text, CancellationToken ct) =>
        _state.SilentMode.HasFlag(SilentModeFlags.Private)
            ? Task.CompletedTask
            : _bot.SendMessageAsync(nick, text, ct);

    /// <inheritdoc />
    public Task NoticeUser(string nick, string text, CancellationToken ct) =>
        _state.SilentMode.HasFlag(SilentModeFlags.Private)
            ? Task.CompletedTask
            : _bot.SendNoticeAsync(nick, text, ct);

    /// <inheritdoc />
    public Task LogAndSendToChannel(string text, CancellationToken ct)
    {
        _modLog.Append(text);
        return SendToChannel(text, ct);
    }
}
