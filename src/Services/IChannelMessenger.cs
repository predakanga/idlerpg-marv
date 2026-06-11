namespace Marv.Plugins.IdleRpg.Services;

/// <summary>Centralizes message sending with silent-mode suppression.</summary>
public interface IChannelMessenger
{
    /// <summary>Sends a message to the game channel (suppressed when Channel flag set).</summary>
    Task SendToChannel(string text, CancellationToken ct);

    /// <summary>Sends a private message to a user (suppressed when Private flag set).</summary>
    Task SendToUser(string nick, string text, CancellationToken ct);

    /// <summary>Sends a notice to a user (suppressed when Private flag set).</summary>
    Task NoticeUser(string nick, string text, CancellationToken ct);

    /// <summary>Logs to the modifier log and sends to the channel.</summary>
    Task LogAndSendToChannel(string text, CancellationToken ct);
}
