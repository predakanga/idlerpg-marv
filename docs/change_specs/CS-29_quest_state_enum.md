# CS-29: Add `QuestState` enum to `Quest` model

**Severity:** Low
**Category:** Refactoring — type safety
**Dependencies:** None

## Problem

The `Quest` model represents its state through two separate properties:
- `IsActive` — derived from `Questers.Count > 0`
- `Stage` — an integer (1 or 2, only meaningful during movement quests)

This allows invalid states: `Stage = 2` with an empty `Questers` list,
or `Stage = 1` with `QTime` set for a timed quest. The meaning of `Stage`
is not self-documenting — a reader must know that 1 means "heading to P1"
and 2 means "heading to P2."

## Required changes

### `src/Models/Quest.cs`

Add an enum:

```csharp
public enum QuestState
{
    Inactive,
    TimedActive,
    MovementStage1,
    MovementStage2,
}
```

Replace `Stage` (int) and `IsActive` (derived bool) with a single
property:

```csharp
public QuestState State { get; set; } = QuestState.Inactive;
```

Update `IsActive` to be derived from `State != QuestState.Inactive`.

Update `Clear(long nextQuestTime)` to set `State = QuestState.Inactive`.

Remove the `Stage` property.

### Call site updates

#### `src/Engine/QuestEngine.cs`

- `TryStartQuest`:
  - Timed: set `State = QuestState.TimedActive`.
  - Movement: set `State = QuestState.MovementStage1`.
- `CheckTimedQuestCompletion`:
  - Check `quest.State == QuestState.TimedActive` instead of
    `quest.IsActive && quest.Type == QuestType.Timed`.

#### `src/Engine/GameClock.cs`

- Quest management section in `Tick()`:
  - Replace `quest.IsActive && quest.Type == QuestType.Timed` with
    `quest.State == QuestState.TimedActive`.
  - Replace `!quest.IsActive` with `quest.State == QuestState.Inactive`.

#### `src/Engine/MovementEngine.cs`

- `MovePlayers`:
  - Replace `quest.Type == QuestType.Movement && quest.IsActive` with
    `quest.State is QuestState.MovementStage1 or QuestState.MovementStage2`.
- `MoveWithQuest`:
  - Replace `quest.Stage == 1` with
    `quest.State == QuestState.MovementStage1`.
  - Replace `quest.Stage = 2` with
    `quest.State = QuestState.MovementStage2`.
  - Replace `quest.Stage == 2 && allReached` with
    `quest.State == QuestState.MovementStage2 && allReached`.
  - Target selection: `quest.State == QuestState.MovementStage1 ? quest.P1 : quest.P2`.

#### `src/Handlers/PlayerCommandHandlers.cs`

- `HandleQuest`:
  - Replace `quest.IsActive` with `quest.State != QuestState.Inactive`.
  - Replace `quest.Type == QuestType.Timed` with
    `quest.State == QuestState.TimedActive`.

#### `src/Engine/QuestEngine.cs` — `WriteQuestFile`

- Replace `quest.Type == QuestType.Timed` with
  `quest.State == QuestState.TimedActive`.
- Replace `quest.Type == QuestType.Movement` with
  `quest.State is QuestState.MovementStage1 or QuestState.MovementStage2`.
- The `Y 2` / `S {stage}` line: derive stage number from
  `quest.State == QuestState.MovementStage1 ? 1 : 2`.

### `QuestType` enum

The `QuestType` enum can be kept for event text classification (the loaded
templates still have a type). The `Quest.Type` property can be removed if
`State` fully replaces it, or kept as a derived property:

```csharp
public QuestType Type => State switch
{
    QuestState.TimedActive => QuestType.Timed,
    _ => QuestType.Movement,
};
```

### Tests

- Update `tests/Models/QuestTests.cs` (if it exists) or add tests:
  - `Clear()` sets state to `Inactive`.
  - `IsActive` is true for all non-Inactive states.
  - Invalid state transitions are not possible (no `Stage = 2` with
    empty questers).
- Update `tests/Engine/QuestEngineTests.cs` for new state enum usage.
