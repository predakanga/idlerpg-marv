using Marv.Core.Platform;
using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Persistence;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Engine;

/// <summary>
/// The main game tick, equivalent to rpcheck() in the original.
/// Called every <see cref="IdleRpgConfig.SelfClock"/> seconds.
/// </summary>
public sealed class GameClock
{
    private readonly GameState _state;
    private readonly IdleRpgConfig _config;
    private readonly IBot _bot;
    private readonly IChannelMessenger _messenger;
    private readonly ChannelTracker _channelTracker;
    private readonly IPlayerStore _playerStore;
    private readonly EventEngine _events;
    private readonly CombatEngine _combat;
    private readonly MovementEngine _movement;
    private readonly QuestEngine _quest;

    /// <summary>Creates a new game clock.</summary>
    public GameClock(
        GameState state,
        IdleRpgConfig config,
        IBot bot,
        IChannelMessenger messenger,
        ChannelTracker channelTracker,
        IPlayerStore playerStore,
        EventEngine events,
        CombatEngine combat,
        MovementEngine movement,
        QuestEngine quest)
    {
        _state = state;
        _config = config;
        _bot = bot;
        _messenger = messenger;
        _channelTracker = channelTracker;
        _playerStore = playerStore;
        _events = events;
        _combat = combat;
        _movement = movement;
        _quest = quest;
    }

    /// <summary>Runs one game tick.</summary>
    public async Task Tick(CancellationToken ct)
    {
        _state.LastReg = 0;
        var online = _state.Players.Values.Count(p => p.Online);
        if (online == 0) return;

        var onlineEvil = _state.Players.Values.Count(p => p.Online && p.Alignment == Alignment.Evil);
        var onlineGood = _state.Players.Values.Count(p => p.Online && p.Alignment == Alignment.Good);

        // Random events
        await TriggerRandomEvents(online, onlineEvil, onlineGood, ct);

        // Movement and collision fights
        await _movement.MovePlayers(ct);

        // Process map items (degrade over time)
        ProcessItems();

        // Quest management
        if (_state.Quest.State == QuestState.TimedActive)
            await _quest.CheckTimedQuestCompletion(ct);
        else if (_state.Quest.State == QuestState.Inactive && _state.Clock.Now > _state.Quest.QTime)
            await _quest.TryStartQuest(ct);

        // Periodic reports
        await PeriodicTasks(online, ct);

        // Level progression
        await ProcessLevels(ct);
    }

    private async Task TriggerRandomEvents(int online, int onlineEvil, int onlineGood, CancellationToken ct)
    {
        var rng = _state.Rng;
        var sc = _config.SelfClock;

        if (!_config.NoScale)
        {
            if (rng.NextDouble() * (20.0 * 86400 / sc) < online) await _events.HandOfGod(ct);
            if (rng.NextDouble() * (24.0 * 86400 / sc) < online) await _combat.TeamBattle(ct);
            if (rng.NextDouble() * (8.0 * 86400 / sc) < online) await _events.Calamity(ct);
            if (rng.NextDouble() * (4.0 * 86400 / sc) < online) await _events.Godsend(ct);
        }
        else
        {
            if (rng.Next(4000) < 1) await _events.HandOfGod(ct);
            if (rng.Next(4000) < 1) await _combat.TeamBattle(ct);
            if (rng.Next(4000) < 1) await _events.Calamity(ct);
            if (rng.Next(2000) < 1) await _events.Godsend(ct);
        }

        if (rng.NextDouble() * (8.0 * 86400 / sc) < onlineEvil) await _events.Evilness(ct);
        if (rng.NextDouble() * (12.0 * 86400 / sc) < onlineGood) await _events.Goodness(ct);
        if (rng.NextDouble() * (10.0 * 86400 / sc) < 1) await _events.War(ct);
    }

    private async Task PeriodicTasks(int online, CancellationToken ct)
    {
        var report = _state.RpReport;
        var oldReport = _state.OldRpReport;

        // Write quest file every 2 minutes
        if (report % 120 < oldReport % 120 && _config.WriteQuestFile)
            _quest.WriteQuestFile();

        // Top players report every 10 hours
        if (report > 0 && report % 36000 < oldReport % 36000)
        {
            var sorted = _state.Players
                .OrderByDescending(kv => kv.Value.Level)
                .ThenBy(kv => kv.Value.Next)
                .ToList();

            if (sorted.Count > 0)
                await _messenger.SendToChannel("IdleRPG Top Players:", ct);

            for (var i = 0; i < Math.Min(5, sorted.Count); i++)
            {
                var (name, p) = sorted[i];
                await _messenger.SendToChannel($"{name}, the level {p.Level} {p.Class}, is #{i + 1}! Next level in {DurationFormatter.Format(p.Next)}.", ct);
            }

            // Update topic
            var top = string.Join(" ",
                sorted.Take(3).Select((kv, i) =>
                    $"#{i + 1}: {kv.Key}, lv. {kv.Value.Level} {kv.Value.Class};"));
            await _bot.SetTopicAsync(_config.BotChan, $"{_config.HelpUrl} {top}", ct);

            // Backup
            DatabaseBackup.Backup(_config.DbFile, _config.ItemDbFile, _state.Clock.Now);
        }

        // Hourly: challenge level 45+ player, remove bans
        if (report % 3600 < oldReport % 3600 && report > 0)
        {
            var highLevel = _state.Players
                .Where(kv => kv.Value.Online && kv.Value.Level > 44)
                .Select(kv => kv.Key)
                .ToList();

            if (highLevel.Count > 0 &&
                (double)highLevel.Count / online > 0.15)
            {
                await _combat.ChallengeOpp(highLevel[_state.Rng.Next(highLevel.Count)], ct);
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
            if (_bot.Self.Nick != _state.PrimNick)
                await _bot.ChangeNickAsync(_state.PrimNick, ct);
        }

        // Every 10 minutes in pause mode: warn
        if (report % 600 < oldReport % 600 && _state.PauseMode)
        {
            await _messenger.SendToChannel("WARNING: Cannot write database in PAUSE mode!", ct);
        }
    }

    private async Task ProcessLevels(CancellationToken ct)
    {
        if (_state.LastTime == 1) return;

        var curTime = _state.Clock.Now;
        var elapsed = curTime - _state.LastTime;

        foreach (var (name, player) in _state.Players)
        {
            if (!player.Online || string.IsNullOrEmpty(player.Nick))
                continue;

            if (!_channelTracker.IsOnChannel(player.Nick))
                continue;

            player.Next -= elapsed;
            player.Idled += elapsed;

            if (player.Next < 1)
            {
                var ttl = _state.LevelCalc.Ttl(player.Level);
                player.Level++;
                player.Next += ttl;

                await _messenger.SendToChannel($"{name}, the {player.Class}, has attained level {player.Level}! Next level in {DurationFormatter.Format(ttl)}.", ct);

                await _events.FindItem(name, ct);
                await _combat.ChallengeOpp(name, ct);
            }
        }

        // Save database every 60 seconds
        if (!_state.PauseMode && _state.RpReport % 60 < _state.OldRpReport % 60)
        {
            _playerStore.Save(_state.Players);
        }

        _state.OldRpReport = _state.RpReport;
        _state.RpReport += elapsed;
        _state.LastTime = curTime;
    }

    private void ProcessItems()
    {
        var curTime = _state.Clock.Now;
        var toRemove = new List<string>();

        foreach (var (key, items) in _state.MapItems)
        {
            for (var i = items.Count - 1; i >= 0; i--)
            {
                var item = items[i];
                var ttl = (long)(_config.RpItemBase * _state.LevelCalc.Ttl(item.Level.Level) / 600.0);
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
            _state.MapItems.Remove(key);
    }
}
