using Marv.Core.Platform;
using Marv.Plugins.IdleRpg.Models;

namespace Marv.Plugins.IdleRpg.Engine;

/// <summary>
/// Manages the quest system: initialization, completion, penalty for
/// questers who quit/part, and quest file writing.
/// </summary>
public sealed class QuestEngine
{
    private readonly GameState _state;
    private readonly IdleRpgConfig _config;
    private readonly IBot _bot;

    private List<(QuestType Type, string Text, int[]? P1, int[]? P2)> _questTexts = [];

    /// <summary>Creates a new quest engine.</summary>
    public QuestEngine(GameState state, IdleRpgConfig config, IBot bot)
    {
        _state = state;
        _config = config;
        _bot = bot;
    }

    /// <summary>Loads quest texts from the events file.</summary>
    public void LoadQuests()
    {
        _questTexts = [];

        if (!File.Exists(_config.EventsFile))
            return;

        foreach (var line in File.ReadLines(_config.EventsFile))
        {
            if (line.StartsWith("Q1 "))
            {
                _questTexts.Add((QuestType.Timed, line[3..], null, null));
            }
            else if (line.StartsWith("Q2 "))
            {
                var parts = line[3..].Split(' ', 5);
                if (parts.Length >= 5 &&
                    int.TryParse(parts[0], out var x1) &&
                    int.TryParse(parts[1], out var y1) &&
                    int.TryParse(parts[2], out var x2) &&
                    int.TryParse(parts[3], out var y2))
                {
                    _questTexts.Add((QuestType.Movement, parts[4], [x1, y1], [x2, y2]));
                }
            }
        }
    }

    private Task ChanMsg(string text, CancellationToken ct) =>
        (_state.SilentMode & 1) != 0
            ? Task.CompletedTask
            : _bot.SendMessageAsync(_config.BotChan, text, ct);

    private Task LoggedChanMsg(string text, CancellationToken ct)
    {
        _state.ModLog.Append(text);
        return ChanMsg(text, ct);
    }

    /// <summary>
    /// Attempts to start a new quest. Requires 4+ eligible players
    /// (level 40+, online 10+ hours).
    /// </summary>
    public async Task TryStartQuest(CancellationToken ct)
    {
        var now = _state.Clock.Now;
        var eligible = _state.Players
            .Where(kv => kv.Value.Online &&
                         kv.Value.Level > 39 &&
                         now - kv.Value.LastLogin > 36000)
            .Select(kv => kv.Key)
            .ToList();

        if (eligible.Count < 4)
            return;

        while (eligible.Count > 4)
            eligible.RemoveAt(_state.Rng.Next(eligible.Count));

        if (_questTexts.Count == 0)
            return;

        var chosen = _questTexts[_state.Rng.Next(_questTexts.Count)];
        var quest = _state.Quest;
        quest.Questers.Clear();
        quest.Questers.AddRange(eligible);
        quest.Text = chosen.Text;

        if (chosen.Type == QuestType.Timed)
        {
            quest.State = QuestState.TimedActive;
            quest.QTime = now + 43200 + _state.Rng.Next(43201); // 12-24 hours
            var questers = $"{eligible[0]}, {eligible[1]}, {eligible[2]}, and {eligible[3]}";
            await ChanMsg($"{questers} have been chosen by the gods to {quest.Text}. Quest to end in {DurationFormatter.Format(quest.QTime - now)}.", ct);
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
            await ChanMsg(msg, ct);
        }

        WriteQuestFile();
    }

    /// <summary>
    /// Checks if a timed quest has completed and awards the questers.
    /// </summary>
    public async Task CheckTimedQuestCompletion(CancellationToken ct)
    {
        var quest = _state.Quest;
        if (quest.State != QuestState.TimedActive)
            return;

        if (_state.Clock.Now <= quest.QTime)
            return;

        var questers = $"{quest.Questers[0]}, {quest.Questers[1]}, {quest.Questers[2]}, and {quest.Questers[3]}";
        await LoggedChanMsg($"{questers} have blessed the realm by completing their quest! 25% of their burden is eliminated.", ct);

        foreach (var q in quest.Questers)
        {
            if (_state.Players.TryGetValue(q, out var player))
                player.Next = (long)(player.Next * 0.75);
        }

        quest.Clear(_state.Clock.Now + 21600);
        WriteQuestFile();
    }

    /// <summary>
    /// Applies a quest penalty when a quester quits/parts/etc. All online
    /// players receive a 15-step penalty.
    /// </summary>
    public async Task QuestPenCheck(string username, CancellationToken ct)
    {
        var quest = _state.Quest;
        if (!quest.Questers.Contains(username)) return;

        await LoggedChanMsg($"{username}'s prudence and self-regard has brought the wrath of the gods upon the realm. All your great wickedness makes you as it were heavy with lead, and to tend downwards with great weight and pressure towards hell. Therefore have you drawn yourselves 15 steps closer to that gaping maw.", ct);

        foreach (var (_, player) in _state.Players)
        {
            if (!player.Online) continue;
            var gain = 15 * _state.LevelCalc.PenaltyTtl(player.Level) / _config.RpBase;
            player.PenQuest += gain;
            player.Next += gain;
        }

        quest.Clear(_state.Clock.Now + 43200);
        WriteQuestFile();
    }

    /// <summary>Writes quest info to a file for external tools.</summary>
    public void WriteQuestFile()
    {
        if (!_config.WriteQuestFile) return;

        var quest = _state.Quest;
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
                if (_state.Players.TryGetValue(name, out var p))
                    writer.WriteLine($"P{i + 1} {name} {p.X} {p.Y}");
                else
                    writer.WriteLine($"P{i + 1} {name} 0 0");
            }
        }
    }
}
