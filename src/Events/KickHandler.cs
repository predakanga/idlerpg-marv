using Marv.Core.Events;
using Marv.Core.Platform;
using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Events;

/// <summary>Handles a user being kicked from the channel.</summary>
[HandlerGroup]
public sealed class KickHandler
{
    private readonly PlayerRepository _players;
    private readonly QuestEngine _questEngine;
    private readonly PenaltyCalculator _penaltyCalc;
    private readonly IBot _bot;
    private readonly ChannelTracker _channelTracker;

    /// <summary>Creates a new instance.</summary>
    public KickHandler(PlayerRepository players, QuestEngine questEngine, PenaltyCalculator penaltyCalc, IBot bot, ChannelTracker channelTracker)
    {
        _players = players;
        _questEngine = questEngine;
        _penaltyCalc = penaltyCalc;
        _bot = bot;
        _channelTracker = channelTracker;
    }

    /// <summary>Handles a user being kicked from the channel.</summary>
    [OnEvent]
    public async Task Handle(UserKickedEvent evt, CancellationToken ct)
    {
        var nick = evt.Kicked.Nick;
        var player = _players.FindByNick(nick);

        if (player is not null)
        {
            await _questEngine.QuestPenCheck(player.Name, ct);
            var pen = _penaltyCalc.CalculatePenalty(PenaltyType.Kick, player.Level);
            player.PenKick += pen;
            player.Next += pen;
            _players.SetOffline(player.Name);
            await _bot.SendNoticeAsync(nick, $"Penalty of {DurationFormatter.Format(pen)} added to your timer for being kicked.", ct);
        }

        _channelTracker.TrackLeave(nick);
    }
}
