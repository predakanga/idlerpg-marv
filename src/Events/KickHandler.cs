using Marv.Core.Events;
using Marv.Core.Platform;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Events;

/// <summary>Handles a user being kicked from the channel.</summary>
public sealed class KickHandler
{
    private readonly GameState _state;
    private readonly QuestEngine _questEngine;
    private readonly PenaltyCalculator _penaltyCalc;
    private readonly IBot _bot;
    private readonly ChannelTracker _channelTracker;

    /// <summary>Creates a new instance.</summary>
    public KickHandler(GameState state, QuestEngine questEngine, PenaltyCalculator penaltyCalc, IBot bot, ChannelTracker channelTracker)
    {
        _state = state;
        _questEngine = questEngine;
        _penaltyCalc = penaltyCalc;
        _bot = bot;
        _channelTracker = channelTracker;
    }

    /// <summary>Handles a user being kicked from the channel.</summary>
    public async Task Handle(UserKickedEvent evt, CancellationToken ct)
    {
        var nick = evt.Kicked.Nick;
        var player = _state.Players.FindByNick(nick);

        if (player is not null)
        {
            await _questEngine.QuestPenCheck(player.Name, ct);
            var pen = _penaltyCalc.CalculatePenalty(PenaltyType.Kick, player.Level);
            player.PenKick += pen;
            player.Next += pen;
            _state.Players.SetOffline(player.Name);
            await _bot.SendNoticeAsync(nick, $"Penalty of {DurationFormatter.Format(pen)} added to your timer for being kicked.", ct);
        }

        _channelTracker.TrackLeave(nick);
    }
}
