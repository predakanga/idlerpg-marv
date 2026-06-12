using Marv.Core.Events;
using Marv.Core.Platform;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Events;

/// <summary>Handles a user parting the game channel.</summary>
public sealed class PartHandler
{
    private readonly GameState _state;
    private readonly QuestEngine _questEngine;
    private readonly PenaltyCalculator _penaltyCalc;
    private readonly IBot _bot;
    private readonly ChannelTracker _channelTracker;

    /// <summary>Creates a new instance.</summary>
    public PartHandler(GameState state, QuestEngine questEngine, PenaltyCalculator penaltyCalc, IBot bot, ChannelTracker channelTracker)
    {
        _state = state;
        _questEngine = questEngine;
        _penaltyCalc = penaltyCalc;
        _bot = bot;
        _channelTracker = channelTracker;
    }

    /// <summary>Handles a user parting the game channel.</summary>
    public async Task Handle(UserPartedEvent evt, CancellationToken ct)
    {
        var nick = evt.User.Nick;
        var player = _state.Players.FindByNick(nick);

        if (player is not null)
        {
            await _questEngine.QuestPenCheck(player.Name, ct);
            var pen = _penaltyCalc.CalculatePenalty(PenaltyType.Part, player.Level);
            player.PenPart += pen;
            player.Next += pen;
            _state.Players.SetOffline(player.Name);
            await _bot.SendNoticeAsync(nick, $"Penalty of {DurationFormatter.Format(pen)} added to your timer for parting.", ct);
        }

        _channelTracker.TrackLeave(nick);
    }
}
