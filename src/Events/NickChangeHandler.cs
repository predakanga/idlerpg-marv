using Marv.Core;
using Marv.Core.Events;
using Marv.Core.Platform;
using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Services;
using Microsoft.Extensions.Options;

namespace Marv.Plugins.IdleRpg.Events;

/// <summary>Handles a nick change.</summary>
[HandlerGroup]
public sealed class NickChangeHandler
{
    private readonly PlayerRepository _players;
    private readonly IBot _bot;
    private readonly string _botNick;
    private readonly QuestEngine _questEngine;
    private readonly PenaltyCalculator _penaltyCalc;
    private readonly ChannelTracker _channelTracker;

    /// <summary>Creates a new instance.</summary>
    public NickChangeHandler(PlayerRepository players, IBot bot, IOptions<MarvConfiguration> marvConfig, QuestEngine questEngine, PenaltyCalculator penaltyCalc, ChannelTracker channelTracker)
    {
        _players = players;
        _bot = bot;
        _botNick = marvConfig.Value.Nick;
        _questEngine = questEngine;
        _penaltyCalc = penaltyCalc;
        _channelTracker = channelTracker;
    }

    /// <summary>Handles a nick change.</summary>
    [OnEvent]
    public async Task Handle(NickChangedEvent evt, CancellationToken ct)
    {
        var oldNick = evt.OldNick;
        var newNick = evt.User.Nick;
        var player = _players.FindByNick(oldNick);

        if (oldNick == _bot.Self.Nick)
            return;

        if (oldNick == _botNick)
        {
            await _bot.ChangeNickAsync(_botNick, ct);
        }

        if (player is not null)
        {
            await _questEngine.QuestPenCheck(player.Name, ct);
            var pen = _penaltyCalc.CalculatePenalty(PenaltyType.Nick, player.Level);
            player.PenNick += pen;
            player.Next += pen;
            var newUserHost = player.UserHost.Replace(oldNick, newNick);
            _players.UpdateNick(player.Name, newNick, newUserHost);
            await _bot.SendNoticeAsync(newNick, $"Penalty of {DurationFormatter.Format(pen)} added to your timer for nick change.", ct);
        }

        _channelTracker.TrackNickChange(oldNick, newNick);
    }
}
