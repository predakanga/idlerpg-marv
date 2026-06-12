using Marv.Core;
using Marv.Core.Platform;
using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Persistence;
using Marv.Plugins.IdleRpg.Services;
using Microsoft.Extensions.Options;

namespace Marv.Plugins.IdleRpg.Engine;

/// <summary>
/// The main game tick, equivalent to rpcheck() in the original.
/// Called every <see cref="IdleRpgConfig.SelfClock"/> seconds.
/// </summary>
public sealed class GameClock
{
    private readonly PlayerRepository _players;
    private readonly IGameClock _clock;
    private readonly LevelCalculator _levelCalc;
    private readonly Random _rng;
    private readonly MapItemManager _mapItems;
    private readonly IdleRpgConfig _config;
    private readonly IBot _bot;
    private readonly string _botNick;
    private readonly IChannelMessenger _messenger;
    private readonly ChannelTracker _channelTracker;
    private readonly IPlayerStore _playerStore;
    private readonly EventEngine _events;
    private readonly CombatEngine _combat;
    private readonly MovementEngine _movement;
    private readonly QuestEngine _quest;
    private readonly NetsplitTracker _netsplitTracker;
    private readonly PenaltyCalculator _penaltyCalc;

    private long _rpReport;
    private long _oldRpReport;
    private long _lastTime = 1;

    /// <summary>Creates a new game clock.</summary>
    public GameClock(
        PlayerRepository players,
        IGameClock clock,
        LevelCalculator levelCalc,
        Random rng,
        MapItemManager mapItems,
        IdleRpgConfig config,
        IBot bot,
        IOptions<MarvConfiguration> marvConfig,
        IChannelMessenger messenger,
        ChannelTracker channelTracker,
        IPlayerStore playerStore,
        EventEngine events,
        CombatEngine combat,
        MovementEngine movement,
        QuestEngine quest,
        NetsplitTracker netsplitTracker,
        PenaltyCalculator penaltyCalc)
    {
        _players = players;
        _clock = clock;
        _levelCalc = levelCalc;
        _rng = rng;
        _mapItems = mapItems;
        _config = config;
        _bot = bot;
        _botNick = marvConfig.Value.Nick;
        _messenger = messenger;
        _channelTracker = channelTracker;
        _playerStore = playerStore;
        _events = events;
        _combat = combat;
        _movement = movement;
        _quest = quest;
        _netsplitTracker = netsplitTracker;
        _penaltyCalc = penaltyCalc;
    }

    /// <summary>Initializes the tick timer (called when the bot joins the channel).</summary>
    public void InitializeTickTime() => _lastTime = _clock.Now;

    /// <summary>Runs one game tick.</summary>
    public async Task Tick(CancellationToken ct)
    {
        CheckSplits();
        var online = _players.OnlineCount;
        if (online == 0) return;

        var onlineEvil = _players.OnlinePlayers.Count(p => p.Alignment == Alignment.Evil);
        var onlineGood = _players.OnlinePlayers.Count(p => p.Alignment == Alignment.Good);

        // Random events
        await TriggerRandomEvents(online, onlineEvil, onlineGood, ct);

        // Movement and collision fights (skip until first tick completes)
        if (_lastTime > 1)
            await _movement.MovePlayers(_quest.Quest, ct);

        // Process map items (degrade over time)
        ProcessItems();

        // Quest management
        if (_quest.Quest.State == QuestState.TimedActive)
            await _quest.CheckTimedQuestCompletion(ct);
        else if (_quest.Quest.State == QuestState.Inactive && _clock.Now > _quest.Quest.QTime)
            await _quest.TryStartQuest(ct);

        // Periodic reports
        await PeriodicTasks(online, ct);

        // Level progression
        await ProcessLevels(ct);
    }

    private async Task TriggerRandomEvents(int online, int onlineEvil, int onlineGood, CancellationToken ct)
    {
        var sc = _config.SelfClock;

        if (!_config.NoScale)
        {
            if (_rng.NextDouble() * (20.0 * 86400 / sc) < online) await _events.HandOfGod(ct);
            if (_rng.NextDouble() * (24.0 * 86400 / sc) < online) await _combat.TeamBattle(ct);
            if (_rng.NextDouble() * (8.0 * 86400 / sc) < online) await _events.Calamity(ct);
            if (_rng.NextDouble() * (4.0 * 86400 / sc) < online) await _events.Godsend(ct);
        }
        else
        {
            if (_rng.Next(4000) < 1) await _events.HandOfGod(ct);
            if (_rng.Next(4000) < 1) await _combat.TeamBattle(ct);
            if (_rng.Next(4000) < 1) await _events.Calamity(ct);
            if (_rng.Next(2000) < 1) await _events.Godsend(ct);
        }

        if (_rng.NextDouble() * (8.0 * 86400 / sc) < onlineEvil) await _events.Evilness(ct);
        if (_rng.NextDouble() * (12.0 * 86400 / sc) < onlineGood) await _events.Goodness(ct);
        if (_rng.NextDouble() * (10.0 * 86400 / sc) < 1) await _events.War(ct);
    }

    private async Task PeriodicTasks(int online, CancellationToken ct)
    {
        var report = _rpReport;
        var oldReport = _oldRpReport;

        // Write quest file every 2 minutes
        if (report % 120 < oldReport % 120 && _config.WriteQuestFile)
            _quest.WriteQuestFile();

        // Top players report every 10 hours
        if (report > 0 && report % 36000 < oldReport % 36000)
        {
            var sorted = _players.All
                .OrderByDescending(p => p.Level)
                .ThenBy(p => p.Next)
                .ToList();

            if (sorted.Count > 0)
                await _messenger.SendToChannel("IdleRPG Top Players:", ct);

            for (var i = 0; i < Math.Min(5, sorted.Count); i++)
            {
                var p = sorted[i];
                await _messenger.SendToChannel($"{p.Name}, the level {p.Level} {p.Class}, is #{i + 1}! Next level in {DurationFormatter.Format(p.Next)}.", ct);
            }

            // Update topic
            var top = string.Join(" ",
                sorted.Take(3).Select((p, i) =>
                    $"#{i + 1}: {p.Name}, lv. {p.Level} {p.Class};"));
            await _bot.SetTopicAsync(_config.BotChan, $"{_config.HelpUrl} {top}", ct);

            // Backup
            DatabaseBackup.Backup(_config.DbFile, _config.ItemDbFile, _clock.Now);
        }

        // Hourly: challenge level 45+ player, remove bans
        if (report % 3600 < oldReport % 3600 && report > 0)
        {
            var highLevel = _players.OnlinePlayers
                .Where(p => p.Level > 44)
                .Select(p => p.Name)
                .ToList();

            if (highLevel.Count > 0 &&
                (double)highLevel.Count / online > 0.15)
            {
                await _combat.ChallengeOpp(highLevel[_rng.Next(highLevel.Count)], ct);
            }

            // Remove accumulated bans
            foreach (var ban in _channelTracker.DrainBans())
            {
                await _bot.SetModeAsync(_config.BotChan, "-b", ban, ct);
            }
        }

        // Every 30 minutes: try to reclaim primary nick
        if (report % 1800 < oldReport % 1800)
        {
            if (_bot.Self.Nick != _botNick)
                await _bot.ChangeNickAsync(_botNick, ct);
        }

        // Every 10 minutes in pause mode: warn
        if (report % 600 < oldReport % 600 && _config.PauseMode)
        {
            await _messenger.SendToChannel("WARNING: Cannot write database in PAUSE mode!", ct);
        }
    }

    private async Task ProcessLevels(CancellationToken ct)
    {
        if (_lastTime == 1) return;

        var curTime = _clock.Now;
        var elapsed = curTime - _lastTime;

        foreach (var player in _players.OnlinePlayers.ToList())
        {
            if (string.IsNullOrEmpty(player.Nick))
                continue;

            if (!_channelTracker.IsOnChannel(player.Nick))
                continue;

            player.Next -= elapsed;
            player.Idled += elapsed;

            if (player.Next < 1)
            {
                var ttl = _levelCalc.Ttl(player.Level);
                player.Level++;
                player.Next += ttl;

                await _messenger.SendToChannel($"{player.Name}, the {player.Class}, has attained level {player.Level}! Next level in {DurationFormatter.Format(ttl)}.", ct);

                await _events.FindItem(player.Name, ct);
                await _combat.ChallengeOpp(player.Name, ct);
            }
        }

        // Save database every 60 seconds
        if (!_config.PauseMode && _rpReport % 60 < _oldRpReport % 60)
        {
            _playerStore.Save(_players.ToDictionary());
        }

        _oldRpReport = _rpReport;
        _rpReport += elapsed;
        _lastTime = curTime;
    }

    private void ProcessItems()
    {
        var curTime = _clock.Now;
        var toRemove = new List<string>();

        foreach (var (key, items) in _mapItems.All)
        {
            for (var i = items.Count - 1; i >= 0; i--)
            {
                var item = items[i];
                var ttl = (long)(_config.RpItemBase * _levelCalc.Ttl(item.Level.Level) / 600.0);
                if (ttl <= 0) ttl = 1;

                if (item.LastTime + ttl <= curTime)
                {
                    item.LastTime += ttl;
                    item.Level = ItemCalculator.DowngradeItem(item.Level);
                    if (item.Level.Level == 0)
                        items.RemoveAt(i);
                }
            }

            if (items.Count == 0)
                toRemove.Add(key);
        }

        foreach (var key in toRemove)
        {
            // Parse key back to coordinates to use CleanupEmpty
            var parts = key.Split(':');
            if (parts.Length == 2 && int.TryParse(parts[0], out var x) && int.TryParse(parts[1], out var y))
                _mapItems.CleanupEmpty(x, y);
        }
    }

    private void CheckSplits()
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
