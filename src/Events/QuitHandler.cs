using Marv.Core;
using Marv.Core.Events;
using Marv.Core.Platform;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Services;
using Microsoft.Extensions.Options;

namespace Marv.Plugins.IdleRpg.Events;

/// <summary>Handles a user quitting IRC.</summary>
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

    /// <summary>Removes expired split entries and applies quit penalties.</summary>
    public void CheckSplits()
    {
        if (!_config.DetectSplits) return;

        var expired = _netsplitTracker.GetExpiredSplits(_clock.Now, _config.SplitWait);

        foreach (var (hostmask, account) in expired)
        {
            if (_players[account] is { } player)
            {
                var pen = _penaltyCalc.CalculatePenalty(PenaltyType.Quit, player.Level);
                player.PenQuit += pen;
                player.Next += pen;
                _players.SetOffline(account);
            }
            _netsplitTracker.RemoveSplit(hostmask);
        }
    }
}
