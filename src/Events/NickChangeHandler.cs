using Marv.Core.Events;
using Marv.Core.Platform;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Events;

/// <summary>Handles a nick change.</summary>
public sealed class NickChangeHandler
{
    private readonly GameState _state;
    private readonly IBot _bot;
    private readonly QuestEngine _questEngine;
    private readonly PenaltyCalculator _penaltyCalc;
    private readonly ChannelTracker _channelTracker;

    /// <summary>Creates a new instance.</summary>
    public NickChangeHandler(GameState state, IBot bot, QuestEngine questEngine, PenaltyCalculator penaltyCalc, ChannelTracker channelTracker)
    {
        _state = state;
        _bot = bot;
        _questEngine = questEngine;
        _penaltyCalc = penaltyCalc;
        _channelTracker = channelTracker;
    }

    /// <summary>Handles a nick change.</summary>
    public async Task Handle(NickChangedEvent evt, CancellationToken ct)
    {
        var oldNick = evt.OldNick;
        var newNick = evt.User.Nick;
        var player = _state.Players.FindByNick(oldNick);

        if (oldNick == _bot.Self.Nick)
            return;

        if (oldNick == _state.PrimNick)
        {
            await _bot.ChangeNickAsync(_state.PrimNick, ct);
        }

        if (player is not null)
        {
            await _questEngine.QuestPenCheck(player.Name, ct);
            var pen = _penaltyCalc.CalculatePenalty(PenaltyType.Nick, player.Level);
            player.PenNick += pen;
            player.Next += pen;
            var newUserHost = player.UserHost.Replace(oldNick, newNick);
            _state.Players.UpdateNick(player.Name, newNick, newUserHost);
            await _bot.SendNoticeAsync(newNick, $"Penalty of {DurationFormatter.Format(pen)} added to your timer for nick change.", ct);
        }

        _channelTracker.TrackNickChange(oldNick, newNick);
    }
}
