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

/// <summary>Lifecycle state of the current quest.</summary>
public enum QuestState
{
    /// <summary>No active quest.</summary>
    Inactive,

    /// <summary>Timed quest in progress.</summary>
    TimedActive,

    /// <summary>Movement quest: questers heading to first waypoint.</summary>
    MovementStage1,

    /// <summary>Movement quest: questers heading to second waypoint.</summary>
    MovementStage2,
}

/// <summary>
/// Represents the current quest state. Matches the original bot's <c>%quest</c> hash.
/// </summary>
public sealed class Quest
{
    /// <summary>The four players on this quest (empty list if no active quest).</summary>
    public List<string> Questers { get; set; } = [];

    /// <summary>Current lifecycle state of the quest.</summary>
    public QuestState State { get; set; } = QuestState.Inactive;

    /// <summary>Quest description text from events.txt.</summary>
    public string Text { get; set; } = "";

    /// <summary>
    /// For timed quests: Unix timestamp when the quest ends.
    /// For initial state: time when the next quest may begin.
    /// </summary>
    public long QTime { get; set; }

    /// <summary>First waypoint coordinates for movement quests.</summary>
    public int[] P1 { get; set; } = [0, 0];

    /// <summary>Second waypoint coordinates for movement quests.</summary>
    public int[] P2 { get; set; } = [0, 0];

    /// <summary>Whether a quest is currently active.</summary>
    public bool IsActive => State != QuestState.Inactive;

    /// <summary>Derived quest type from state.</summary>
    public QuestType Type => State == QuestState.TimedActive ? QuestType.Timed : QuestType.Movement;

    /// <summary>Clears the quest state, setting up for the next quest to start after the given delay.</summary>
    public void Clear(long nextQuestTime)
    {
        Questers.Clear();
        QTime = nextQuestTime;
        Text = "";
        State = QuestState.Inactive;
    }
}
