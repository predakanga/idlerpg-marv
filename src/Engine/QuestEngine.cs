using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Engine;

/// <summary>
/// Manages the quest system: initialization, completion, penalty for
/// questers who quit/part, and quest file writing.
/// </summary>
public sealed class QuestEngine
{
    private readonly PlayerRepository _players;
    private readonly IGameClock _clock;
    private readonly LevelCalculator _levelCalc;
    private readonly Random _rng;
    private readonly IdleRpgConfig _config;
    private readonly IChannelMessenger _messenger;
    private readonly IReadOnlyList<EventTextLoader.QuestTemplate> _questTexts;

    /// <summary>The current quest state.</summary>
    public Quest Quest { get; } = new();

    /// <summary>Creates a new quest engine.</summary>
    public QuestEngine(
        PlayerRepository players,
        IGameClock clock,
        LevelCalculator levelCalc,
        Random rng,
        IdleRpgConfig config,
        IChannelMessenger messenger,
        IReadOnlyList<EventTextLoader.QuestTemplate> questTexts)
    {
        _players = players;
        _clock = clock;
        _levelCalc = levelCalc;
        _rng = rng;
        _config = config;
        _messenger = messenger;
        _questTexts = questTexts;
    }

    /// <summary>
    /// Attempts to start a new quest. Requires 4+ eligible players
    /// (level 40+, online 10+ hours).
    /// </summary>
    public async Task TryStartQuest(CancellationToken ct)
    {
        var now = _clock.Now;
        var eligible = _players.OnlinePlayers
            .Where(p => p.Level > 39 && now - p.LastLogin > 36000)
            .Select(p => p.Name)
            .ToList();

        if (eligible.Count < 4)
            return;

        while (eligible.Count > 4)
            eligible.RemoveAt(_rng.Next(eligible.Count));

        if (_questTexts.Count == 0)
            return;

        var chosen = _questTexts[_rng.Next(_questTexts.Count)];
        var quest = Quest;
        quest.Questers.Clear();
        quest.Questers.AddRange(eligible);
        quest.Text = chosen.Text;

        if (chosen.Type == QuestType.Timed)
        {
            quest.State = QuestState.TimedActive;
            quest.QTime = now + 43200 + _rng.Next(43201); // 12-24 hours
            var questers = $"{eligible[0]}, {eligible[1]}, {eligible[2]}, and {eligible[3]}";
            await _messenger.SendToChannel($"{questers} have been chosen by the gods to {quest.Text}. Quest to end in {DurationFormatter.Format(quest.QTime - now)}.", ct);
        }
        else
        {
            quest.P1 = chosen.P1!;
            quest.P2 = chosen.P2!;
            quest.State = QuestState.MovementStage1;
            var questers = $"{eligible[0]}, {eligible[1]}, {eligible[2]}, and {eligible[3]}";
            var msg = $"{questers} have been chosen by the gods to {quest.Text}. Participants must first reach [{quest.P1[0]},{quest.P1[1]}], then [{quest.P2[0]},{quest.P2[1]}].";
            if (!string.IsNullOrEmpty(_config.MapUrl))
                msg += $" See {_config.MapUrl} to monitor their journey's progress.";
            await _messenger.SendToChannel(msg, ct);
        }

        WriteQuestFile();
    }

    /// <summary>
    /// Checks if a timed quest has completed and awards the questers.
    /// </summary>
    public async Task CheckTimedQuestCompletion(CancellationToken ct)
    {
        var quest = Quest;
        if (quest.State != QuestState.TimedActive)
            return;

        if (_clock.Now <= quest.QTime)
            return;

        var questers = $"{quest.Questers[0]}, {quest.Questers[1]}, {quest.Questers[2]}, and {quest.Questers[3]}";
        await _messenger.LogAndSendToChannel($"{questers} have blessed the realm by completing their quest! 25% of their burden is eliminated.", ct);

        foreach (var q in quest.Questers)
        {
            if (_players[q] is { } player)
                player.Next = (long)(player.Next * 0.75);
        }

        quest.Clear(_clock.Now + 21600);
        WriteQuestFile();
    }

    /// <summary>
    /// Applies a quest penalty when a quester quits/parts/etc. All online
    /// players receive a 15-step penalty.
    /// </summary>
    public async Task QuestPenCheck(string username, CancellationToken ct)
    {
        var quest = Quest;
        if (!quest.Questers.Contains(username)) return;

        await _messenger.LogAndSendToChannel($"{username}'s prudence and self-regard has brought the wrath of the gods upon the realm. All your great wickedness makes you as it were heavy with lead, and to tend downwards with great weight and pressure towards hell. Therefore have you drawn yourselves 15 steps closer to that gaping maw.", ct);

        foreach (var player in _players.OnlinePlayers)
        {
            var gain = 15 * _levelCalc.PenaltyTtl(player.Level) / _config.RpBase;
            player.PenQuest += gain;
            player.Next += gain;
        }

        quest.Clear(_clock.Now + 43200);
        WriteQuestFile();
    }

    /// <summary>Writes quest info to a file for external tools.</summary>
    public void WriteQuestFile()
    {
        if (!_config.WriteQuestFile) return;

        var quest = Quest;
        using var writer = new StreamWriter(_config.QuestFilename);

        if (!quest.IsActive) return;

        if (quest.State == QuestState.TimedActive)
        {
            writer.WriteLine($"T {quest.Text}");
            writer.WriteLine("Y 1");
            writer.WriteLine($"S {quest.QTime}");
            writer.WriteLine($"P1 {quest.Questers[0]}");
            writer.WriteLine($"P2 {quest.Questers[1]}");
            writer.WriteLine($"P3 {quest.Questers[2]}");
            writer.WriteLine($"P4 {quest.Questers[3]}");
        }
        else if (quest.State is QuestState.MovementStage1 or QuestState.MovementStage2)
        {
            writer.WriteLine($"T {quest.Text}");
            writer.WriteLine("Y 2");
            writer.WriteLine($"S {(quest.State == QuestState.MovementStage1 ? 1 : 2)}");
            writer.WriteLine($"P {quest.P1[0]} {quest.P1[1]} {quest.P2[0]} {quest.P2[1]}");
            for (var i = 0; i < 4; i++)
            {
                var name = quest.Questers[i];
                if (_players[name] is { } p)
                    writer.WriteLine($"P{i + 1} {name} {p.X} {p.Y}");
                else
                    writer.WriteLine($"P{i + 1} {name} 0 0");
            }
        }
    }
}
