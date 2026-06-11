# CS-19: Extract `IGameClock`

**Severity:** Medium
**Category:** Refactoring — testability
**Dependencies:** None

## Problem

`GameState.Now()` is a static method calling
`DateTimeOffset.UtcNow.ToUnixTimeSeconds()`. Every time-dependent
operation — level progression, quest timers, item degradation, split expiry,
advert-ban timing — calls this directly. Time cannot be controlled in tests,
making deterministic testing of these paths impossible.

## Required changes

### New files

#### `src/Services/IGameClock.cs`

```csharp
public interface IGameClock
{
    long Now();
}
```

#### `src/Services/SystemGameClock.cs`

Production implementation wrapping `DateTimeOffset.UtcNow.ToUnixTimeSeconds()`.

### `src/GameState.cs`

- Remove the static method `public static long Now()`.
- Add a required property: `public required IGameClock Clock { get; init; }`.
- All internal usages of `GameState.Now()` (e.g., in `SnapshotOnlinePlayers`)
  become `Clock.Now()`.

### Call site updates

Every file that calls `GameState.Now()` must switch to `_state.Clock.Now()`
(or receive `IGameClock` directly). Affected files:

- `IdleRpgPlugin.cs` — constructor: pass `SystemGameClock` when building
  `GameState`. The `File.Exists` / load calls use the clock for
  `ItemDatabase.Load`.
- `Engine/GameClock.cs` — `ProcessLevels()`, `PeriodicTasks()`
- `Engine/EventEngine.cs` — `DropItem()` (timestamp on new `MapItem`)
- `Engine/QuestEngine.cs` — `TryStartQuest()`, `CheckTimedQuestCompletion()`,
  `QuestPenCheck()`, `WriteQuestFile()` indirectly via quest time checks
- `Handlers/ChannelEventHandlers.cs` — `HandleJoin()` (join time),
  `HandleQuit()` (split recording), `AutoLoginFromWho()` (login timestamp),
  `CheckSplits()` (expiry check)
- `Handlers/MessagePenaltyHandler.cs` — `HandleChannelMessage()` (advert-ban
  90s window)
- `Handlers/AdminCommandHandlers.cs` — `HandleBackup()` (timestamp),
  `HandleDelold()` (cutoff)
- `Persistence/ItemDatabase.cs` — `Load()` takes a `long currentTime`
  parameter already; callers must pass `clock.Now()` instead of
  `GameState.Now()`.

### Tests

- Add `tests/TestGameClock.cs` — implements `IGameClock` with a settable
  `CurrentTime` property.
- Update existing tests that rely on real time to use `TestGameClock`.
- Add a test verifying that `ItemDatabase.Load` correctly converts age
  values using the provided timestamp.
