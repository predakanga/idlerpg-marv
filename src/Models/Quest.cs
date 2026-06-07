namespace Marv.Plugins.IdleRpg.Models;

/// <summary>
/// The type of quest currently active.
/// </summary>
public enum QuestType
{
    /// <summary>Timed quest: wait for a duration, then reward.</summary>
    Timed = 1,

    /// <summary>Movement quest: questers must reach two waypoints on the map.</summary>
    Movement = 2,
}

/// <summary>
/// Represents the current quest state. Matches the original bot's <c>%quest</c> hash.
/// </summary>
public sealed class Quest
{
    /// <summary>The four players on this quest (empty list if no active quest).</summary>
    public List<string> Questers { get; set; } = [];

    /// <summary>The quest type.</summary>
    public QuestType Type { get; set; } = QuestType.Timed;

    /// <summary>Quest description text from events.txt.</summary>
    public string Text { get; set; } = "";

    /// <summary>
    /// For type 1: Unix timestamp when the quest ends.
    /// For initial state: time when the next quest may begin.
    /// </summary>
    public long QTime { get; set; }

    /// <summary>First waypoint coordinates for type 2 quests.</summary>
    public int[] P1 { get; set; } = [0, 0];

    /// <summary>Second waypoint coordinates for type 2 quests.</summary>
    public int[] P2 { get; set; } = [0, 0];

    /// <summary>Current stage for type 2 quests (1 = heading to P1, 2 = heading to P2).</summary>
    public int Stage { get; set; } = 1;

    /// <summary>Whether a quest is currently active.</summary>
    public bool IsActive => Questers.Count > 0;

    /// <summary>Clears the quest state, setting up for the next quest to start after the given delay.</summary>
    public void Clear(long nextQuestTime)
    {
        Questers.Clear();
        QTime = nextQuestTime;
        Text = "";
        Stage = 1;
    }
}
