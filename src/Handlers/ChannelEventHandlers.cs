using Marv.Core.Events;
using Marv.Core.Platform;
using Marv.Core.Plugin;
using Marv.Core.Protocol;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Handlers;

/// <summary>
/// Handles IRC channel events: join, part, quit, nick change, kick.
/// Applies penalties and manages channel/split tracking.
/// </summary>
public sealed class ChannelEventHandlers
{
    private readonly GameState _state;
    private readonly IdleRpgConfig _config;
    private readonly IBot _bot;
    private readonly QuestEngine _questEngine;
    private readonly PenaltyCalculator _penaltyCalc;
    private readonly IChannelMessenger _messenger;
    private readonly ChannelTracker _channelTracker;
    private readonly NetsplitTracker _netsplitTracker;

    /// <summary>Creates a new handler instance.</summary>
    public ChannelEventHandlers(
        GameState state,
        IdleRpgConfig config,
        IBot bot,
        QuestEngine questEngine,
        PenaltyCalculator penaltyCalc,
        IChannelMessenger messenger,
        ChannelTracker channelTracker,
        NetsplitTracker netsplitTracker)
    {
        _state = state;
        _config = config;
        _bot = bot;
        _questEngine = questEngine;
        _penaltyCalc = penaltyCalc;
        _messenger = messenger;
        _channelTracker = channelTracker;
        _netsplitTracker = netsplitTracker;
    }

    /// <summary>Handles a user joining the game channel.</summary>
    public async Task HandleJoin(UserJoinedEvent evt, CancellationToken ct)
    {
        var nick = evt.User.Nick;
        _channelTracker.TrackJoin(nick, _state.Clock.Now);

        if (nick == _bot.Self.Nick)
        {
            _state.LastTime = _state.Clock.Now;
            if (_netsplitTracker.HasPrevOnline)
                await AutoLoginFromWho(ct);
            return;
        }

        // Netsplit rejoin
        if (_config.DetectSplits)
        {
            var hostmask = evt.User.Hostmask;
            var splitInfo = _netsplitTracker.TryGetSplit(hostmask);
            if (splitInfo is not null)
            {
                _netsplitTracker.RemoveSplit(hostmask);
                if (_state.Players.TryGetValue(splitInfo.Value.Account, out var player))
                {
                    player.Online = true;
                    player.Nick = nick;
                    player.LastLogin = _state.Clock.Now;
                    if (_config.VoiceOnLogin)
                        await _bot.GiveVoiceAsync(_config.BotChan, nick, ct);
                }
                return;
            }
        }

        // Auto-login on rejoin by userhost match
        if (_config.AutoLogin)
        {
            var hostmask = evt.User.Hostmask;
            foreach (var (name, player) in _state.Players)
            {
                if (player.UserHost == hostmask && !player.Online)
                {
                    player.Online = true;
                    player.Nick = nick;
                    player.LastLogin = _state.Clock.Now;
                    if (_config.VoiceOnLogin)
                        await _bot.GiveVoiceAsync(_config.BotChan, nick, ct);

                    await _messenger.SendToChannel($"{name}, the level {player.Level} {player.Class}, is now online from nickname {nick}. Next level in {DurationFormatter.Format(player.Next)}.", ct);
                    await _bot.SendNoticeAsync(nick, $"Logon successful. Next level in {DurationFormatter.Format(player.Next)}.", ct);
                    break;
                }
            }
        }
    }

    /// <summary>Handles a user quitting IRC.</summary>
    public async Task HandleQuit(UserQuitEvent evt, CancellationToken ct)
    {
        var nick = evt.User.Nick;
        var username = _state.FindUser(nick);

        // Check if our primary nick became available
        if (nick == _state.PrimNick && _bot.Self.Nick != _state.PrimNick)
        {
            await _bot.ChangeNickAsync(_state.PrimNick, ct);
        }

        // Netsplit detection: quit message matches "server.name server.name"
        if (_config.DetectSplits && username is not null)
        {
            var quitMsg = evt.Reason ?? "";
            if (NetsplitTracker.IsNetsplitQuit(quitMsg))
            {
                _netsplitTracker.RecordSplit(evt.User.Hostmask, _state.Clock.Now, username);
                _channelTracker.TrackLeave(nick);
                return;
            }
        }

        if (username is not null)
        {
            await _questEngine.QuestPenCheck(username, ct);
            var player = _state.Players[username];
            var pen = _penaltyCalc.CalculatePenalty(PenaltyType.Quit, player.Level);
            player.PenQuit += pen;
            player.Next += pen;
            player.Online = false;
        }

        _channelTracker.TrackLeave(nick);
    }

    /// <summary>Handles a user parting the game channel.</summary>
    public async Task HandlePart(UserPartedEvent evt, CancellationToken ct)
    {
        var nick = evt.User.Nick;
        var username = _state.FindUser(nick);

        if (username is not null)
        {
            await _questEngine.QuestPenCheck(username, ct);
            var player = _state.Players[username];
            var pen = _penaltyCalc.CalculatePenalty(PenaltyType.Part, player.Level);
            player.PenPart += pen;
            player.Next += pen;
            player.Online = false;
            await _bot.SendNoticeAsync(nick, $"Penalty of {DurationFormatter.Format(pen)} added to your timer for parting.", ct);
        }

        _channelTracker.TrackLeave(nick);
    }

    /// <summary>Handles a nick change.</summary>
    public async Task HandleNickChange(NickChangedEvent evt, CancellationToken ct)
    {
        var oldNick = evt.OldNick;
        var newNick = evt.User.Nick;
        var username = _state.FindUser(oldNick);

        if (oldNick == _bot.Self.Nick)
            return;

        // If our primary nick became available
        if (oldNick == _state.PrimNick)
        {
            await _bot.ChangeNickAsync(_state.PrimNick, ct);
        }

        if (username is not null)
        {
            await _questEngine.QuestPenCheck(username, ct);
            var player = _state.Players[username];
            var pen = _penaltyCalc.CalculatePenalty(PenaltyType.Nick, player.Level);
            player.PenNick += pen;
            player.Next += pen;
            player.Nick = newNick;
            player.UserHost = player.UserHost.Replace(oldNick, newNick);
            await _bot.SendNoticeAsync(newNick, $"Penalty of {DurationFormatter.Format(pen)} added to your timer for nick change.", ct);
        }

        _channelTracker.TrackNickChange(oldNick, newNick);
    }

    /// <summary>Handles a user being kicked from the channel.</summary>
    public async Task HandleKick(UserKickedEvent evt, CancellationToken ct)
    {
        var nick = evt.Kicked.Nick;
        var username = _state.Players.Values
            .Where(p => p.Online && string.Equals(p.Nick, nick, StringComparison.OrdinalIgnoreCase))
            .Select(p => p.Name)
            .FirstOrDefault();

        if (username is not null)
        {
            await _questEngine.QuestPenCheck(username, ct);
            var player = _state.Players[username];
            var pen = _penaltyCalc.CalculatePenalty(PenaltyType.Kick, player.Level);
            player.PenKick += pen;
            player.Next += pen;
            player.Online = false;
            await _bot.SendNoticeAsync(nick, $"Penalty of {DurationFormatter.Format(pen)} added to your timer for being kicked.", ct);
        }

        _channelTracker.TrackLeave(nick);
    }

    /// <summary>
    /// Sends WHO #channel, matches replies against PrevOnline, auto-logs matched
    /// players back in, batch-voices them, and reports the count.
    /// </summary>
    private async Task AutoLoginFromWho(CancellationToken ct)
    {
        var replies = await _bot.SendAndAwaitAsync(
            new IrcMessage("WHO", [_config.BotChan]), ct);

        var loggedIn = new List<string>();

        foreach (var msg in replies)
        {
            // 352: RPL_WHOREPLY — params: botnick channel user host server nick flags :hopcount realname
            if (msg.Command != "352" || msg.Parameters.Count < 6)
                continue;

            var user = msg.Parameters[2];
            var host = msg.Parameters[3];
            var whoNick = msg.Parameters[5];
            var userHost = $"{user}@{host}";

            var charName = _netsplitTracker.TryMatchPrevOnline(userHost);
            if (charName is null)
                continue;

            if (!_state.Players.TryGetValue(charName, out var player))
                continue;

            player.Online = true;
            player.Nick = whoNick;
            player.UserHost = $"{whoNick}!{userHost}";
            player.LastLogin = _state.Clock.Now;
            loggedIn.Add(whoNick);

            if (_config.SendUserList)
                await _messenger.SendToChannel($"{charName}, the level {player.Level} {player.Class}, is now online from nickname {whoNick}. Next level in {DurationFormatter.Format(player.Next)}.", ct);
        }

        _netsplitTracker.ClearPrevOnline();

        if (loggedIn.Count == 0)
            return;

        // Batch voice
        if (_config.VoiceOnLogin)
        {
            for (var i = 0; i < loggedIn.Count; i += _config.ModesPerLine)
            {
                var batch = loggedIn.Skip(i).Take(_config.ModesPerLine).ToList();
                var modes = "+" + new string('v', batch.Count);
                var parms = string.Join(" ", batch);
                await _bot.SetModeAsync(_config.BotChan, modes, parms, ct);
            }
        }

        await _messenger.SendToChannel($"{loggedIn.Count} user{(loggedIn.Count != 1 ? "s" : "")} automatically logged in.", ct);
    }

    /// <summary>Removes expired split entries.</summary>
    public void CheckSplits()
    {
        if (!_config.DetectSplits) return;

        var expired = _netsplitTracker.GetExpiredSplits(_state.Clock.Now, _config.SplitWait);

        foreach (var (hostmask, account) in expired)
        {
            if (_state.Players.TryGetValue(account, out var player))
            {
                var pen = _penaltyCalc.CalculatePenalty(PenaltyType.Quit, player.Level);
                player.PenQuit += pen;
                player.Next += pen;
                player.Online = false;
            }
            _netsplitTracker.RemoveSplit(hostmask);
        }
    }
}
