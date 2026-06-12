using Marv.Core;
using Marv.Core.Events;
using Marv.Core.Platform;
using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Services;
using Microsoft.Extensions.Options;

namespace Marv.Plugins.IdleRpg.Events;

/// <summary>Handles a user quitting IRC.</summary>
[HandlerGroup]
public sealed class QuitHandler
{
    private readonly PlayerRepository _players;
    private readonly IGameClock _clock;
    private readonly IdleRpgConfig _config;
    private readonly IBot _bot;
    private readonly string _botNick;
    private readonly QuestEngine _questEngine;
    private readonly PenaltyCalculator _penaltyCalc;
    private readonly ChannelTracker _channelTracker;
    private readonly NetsplitTracker _netsplitTracker;

    /// <summary>Creates a new instance.</summary>
    public QuitHandler(PlayerRepository players, IGameClock clock, IdleRpgConfig config, IBot bot, IOptions<MarvConfiguration> marvConfig, QuestEngine questEngine, PenaltyCalculator penaltyCalc, ChannelTracker channelTracker, NetsplitTracker netsplitTracker)
    {
        _players = players;
        _clock = clock;
        _config = config;
        _bot = bot;
        _botNick = marvConfig.Value.Nick;
        _questEngine = questEngine;
        _penaltyCalc = penaltyCalc;
        _channelTracker = channelTracker;
        _netsplitTracker = netsplitTracker;
    }

    /// <summary>Handles a user quitting IRC.</summary>
    [OnEvent]
    public async Task Handle(UserQuitEvent evt, CancellationToken ct)
    {
        var nick = evt.User.Nick;
        var player = _players.FindByNick(nick);

        if (nick == _botNick && _bot.Self.Nick != _botNick)
        {
            await _bot.ChangeNickAsync(_botNick, ct);
        }

        if (_config.DetectSplits && player is not null)
        {
            var quitMsg = evt.Reason ?? "";
            if (NetsplitTracker.IsNetsplitQuit(quitMsg))
            {
                _netsplitTracker.RecordSplit(evt.User.Hostmask, _clock.Now, player.Name);
                _channelTracker.TrackLeave(nick);
                return;
            }
        }

        if (player is not null)
        {
            await _questEngine.QuestPenCheck(player.Name, ct);
            var pen = _penaltyCalc.CalculatePenalty(PenaltyType.Quit, player.Level);
            player.PenQuit += pen;
            player.Next += pen;
            _players.SetOffline(player.Name);
        }

        _channelTracker.TrackLeave(nick);
    }
}
