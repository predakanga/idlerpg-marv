using Marv.Core.Events;
using Marv.Core.Platform;
using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Core.Protocol;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Events;

/// <summary>Handles a user joining the game channel.</summary>
[HandlerGroup]
public sealed class JoinHandler
{
    private readonly PlayerRepository _players;
    private readonly IGameClock _clock;
    private readonly IdleRpgConfig _config;
    private readonly IBot _bot;
    private readonly IChannelMessenger _messenger;
    private readonly ChannelTracker _channelTracker;
    private readonly NetsplitTracker _netsplitTracker;
    private readonly GameClock _gameClock;

    /// <summary>Creates a new instance.</summary>
    public JoinHandler(PlayerRepository players, IGameClock clock, IdleRpgConfig config, IBot bot, IChannelMessenger messenger, ChannelTracker channelTracker, NetsplitTracker netsplitTracker, GameClock gameClock)
    {
        _players = players;
        _clock = clock;
        _config = config;
        _bot = bot;
        _messenger = messenger;
        _channelTracker = channelTracker;
        _netsplitTracker = netsplitTracker;
        _gameClock = gameClock;
    }

    /// <summary>Handles a user joining the game channel.</summary>
    [OnEvent]
    public async Task Handle(UserJoinedEvent evt, CancellationToken ct)
    {
        var nick = evt.User.Nick;
        _channelTracker.TrackJoin(nick, _clock.Now);

        if (nick == _bot.Self.Nick)
        {
            _gameClock.InitializeTickTime();
            if (_netsplitTracker.HasPrevOnline)
                await AutoLoginFromWho(ct);
            return;
        }

        if (_config.DetectSplits)
        {
            var hostmask = evt.User.Hostmask;
            var splitInfo = _netsplitTracker.TryGetSplit(hostmask);
            if (splitInfo is not null)
            {
                _netsplitTracker.RemoveSplit(hostmask);
                if (_players[splitInfo.Value.Account] is not null)
                {
                    _players.SetOnline(splitInfo.Value.Account, nick, hostmask);
                    _players[splitInfo.Value.Account]!.LastLogin = _clock.Now;
                    if (_config.VoiceOnLogin)
                        await _bot.GiveVoiceAsync(_config.BotChan, nick, ct);
                }
                return;
            }
        }

        if (_config.AutoLogin)
        {
            var hostmask = evt.User.Hostmask;
            foreach (var player in _players.All)
            {
                if (player.UserHost == hostmask && !player.Online)
                {
                    _players.SetOnline(player.Name, nick, hostmask);
                    player.LastLogin = _clock.Now;
                    if (_config.VoiceOnLogin)
                        await _bot.GiveVoiceAsync(_config.BotChan, nick, ct);

                    await _messenger.SendToChannel($"{player.Name}, the level {player.Level} {player.Class}, is now online from nickname {nick}. Next level in {DurationFormatter.Format(player.Next)}.", ct);
                    await _bot.SendNoticeAsync(nick, $"Logon successful. Next level in {DurationFormatter.Format(player.Next)}.", ct);
                    break;
                }
            }
        }
    }

    private async Task AutoLoginFromWho(CancellationToken ct)
    {
        var replies = await _bot.SendAndAwaitAsync(
            new IrcMessage("WHO", [_config.BotChan]), ct);

        var loggedIn = new List<string>();

        foreach (var msg in replies)
        {
            if (msg.Command != "352" || msg.Parameters.Count < 6)
                continue;

            var user = msg.Parameters[2];
            var host = msg.Parameters[3];
            var whoNick = msg.Parameters[5];
            var userHost = $"{user}@{host}";

            var charName = _netsplitTracker.TryMatchPrevOnline(userHost);
            if (charName is null)
                continue;

            if (_players[charName] is not { } player)
                continue;

            _players.SetOnline(charName, whoNick, $"{whoNick}!{userHost}");
            player.LastLogin = _clock.Now;
            loggedIn.Add(whoNick);

            if (_config.SendUserList)
                await _messenger.SendToChannel($"{charName}, the level {player.Level} {player.Class}, is now online from nickname {whoNick}. Next level in {DurationFormatter.Format(player.Next)}.", ct);
        }

        _netsplitTracker.ClearPrevOnline();

        if (loggedIn.Count == 0)
            return;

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
}
