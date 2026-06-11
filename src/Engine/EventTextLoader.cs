using Marv.Plugins.IdleRpg.Models;

namespace Marv.Plugins.IdleRpg.Engine;

/// <summary>
/// Loads event and quest texts from the events file in one pass.
/// Parses <c>C </c>, <c>G </c>, <c>Q1 </c>, and <c>Q2 </c> prefixed lines.
/// </summary>
public static class EventTextLoader
{
    /// <summary>Parsed event and quest texts.</summary>
    public record EventTexts(
        IReadOnlyList<string> Calamities,
        IReadOnlyList<string> Godsends,
        IReadOnlyList<QuestTemplate> Quests);

    /// <summary>A parsed quest template from the events file.</summary>
    public record QuestTemplate(
        QuestType Type,
        string Text,
        int[]? P1,
        int[]? P2);

    /// <summary>Loads all event texts from the given file path.</summary>
    public static EventTexts Load(string eventsFilePath)
    {
        var calamities = new List<string>();
        var godsends = new List<string>();
        var quests = new List<QuestTemplate>();

        if (!File.Exists(eventsFilePath))
            return new EventTexts(calamities, godsends, quests);

        foreach (var line in File.ReadLines(eventsFilePath))
        {
            if (line.StartsWith("C "))
            {
                calamities.Add(line[2..]);
            }
            else if (line.StartsWith("G "))
            {
                godsends.Add(line[2..]);
            }
            else if (line.StartsWith("Q1 "))
            {
                quests.Add(new QuestTemplate(QuestType.Timed, line[3..], null, null));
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
                    quests.Add(new QuestTemplate(QuestType.Movement, parts[4], [x1, y1], [x2, y2]));
                }
            }
        }

        return new EventTexts(calamities, godsends, quests);
    }
}
