# CS-32: Split `ChannelEventHandlers` into per-event classes

**Severity:** Low
**Category:** Refactoring — single responsibility
**Dependencies:** CS-22 (ChannelTracker + NetsplitTracker)

## Problem

`ChannelEventHandlers` (276 lines) handles five different IRC events
(join, quit, part, nick change, kick) in a single class, plus a
`CheckSplits` method called from the game tick and a private
`AutoLoginFromWho` flow. After CS-22 extracts the tracker services,
the remaining event handlers are independent enough to live in their
own files.

## Required changes

### New files

Create one file per event under `src/Events/`:

#### `src/Events/JoinHandler.cs`

Contains `HandleJoin` logic:
- Track the join in `ChannelTracker`.
- If the bot itself joined, set `LastTime` and trigger
  `AutoLoginFromWho` if `PrevOnline` is non-empty.
- Netsplit rejoin detection via `NetsplitTracker`.
- `AutoLogin` config-based rejoin by userhost match.

Also contains the `AutoLoginFromWho` private method (only called from
the join path).

Dependencies: `ChannelTracker`, `NetsplitTracker`, `PlayerRepository`,
`IChannelMessenger`, `IdleRpgConfig`, `IBot`.

#### `src/Events/QuitHandler.cs`

Contains `HandleQuit` logic:
- Primary nick reclaim attempt.
- Netsplit detection via `NetsplitTracker`.
- Penalty application.
- Channel tracking removal.

Dependencies: `ChannelTracker`, `NetsplitTracker`, `PlayerRepository`,
`PenaltyCalculator`, `QuestEngine`, `IBot`, `IdleRpgConfig`.

#### `src/Events/PartHandler.cs`

Contains `HandlePart` logic:
- Penalty application.
- Channel tracking removal.

Dependencies: `ChannelTracker`, `PlayerRepository`, `PenaltyCalculator`,
`QuestEngine`, `IChannelMessenger`.

#### `src/Events/KickHandler.cs`

Contains `HandleKick` logic:
- Penalty application.
- Channel tracking removal.

Dependencies: `ChannelTracker`, `PlayerRepository`, `PenaltyCalculator`,
`QuestEngine`, `IChannelMessenger`.

#### `src/Events/NickChangeHandler.cs`

Contains `HandleNickChange` logic:
- Primary nick reclaim attempt.
- Penalty application.
- Nick update in `ChannelTracker` and `PlayerRepository`.

Dependencies: `ChannelTracker`, `PlayerRepository`, `PenaltyCalculator`,
`QuestEngine`, `IChannelMessenger`, `IBot`.

### `CheckSplits`

This method is called from the game tick (`IdleRpgPlugin.OnGameTick`).
After CS-22, it delegates to `NetsplitTracker.GetExpiredSplits()`. It
can either:
- Move to `NetsplitTracker` itself (it only uses the tracker and
  penalty calculator).
- Stay as a method on `QuitHandler` (since expired splits result in
  the same penalty as a quit).
- Become a standalone `SplitExpiryHandler`.

Recommendation: move it to `NetsplitTracker` as a
`ProcessExpiredSplits(PenaltyCalculator, PlayerRepository)` method,
since it's purely tracker bookkeeping plus penalty application.

### Files to delete

- `src/Handlers/ChannelEventHandlers.cs`

### `src/IdleRpgPlugin.cs`

- Construct each event handler.
- Wire `[OnEvent]` methods to the individual handlers:
  ```csharp
  [OnEvent]
  public Task OnUserJoined(UserJoinedEvent evt, CancellationToken ct) =>
      _joinHandler.Handle(evt, ct);
  ```
- `OnGameTick` — call `_netsplitTracker.ProcessExpiredSplits(...)` (or
  whichever class owns `CheckSplits`).

### Tests

- Move/split `tests/Handlers/ChannelEventHandlerTests.cs` into:
  - `tests/Events/JoinHandlerTests.cs`
  - `tests/Events/QuitHandlerTests.cs`
  - `tests/Events/PartHandlerTests.cs`
  - `tests/Events/KickHandlerTests.cs`
  - `tests/Events/NickChangeHandlerTests.cs`
