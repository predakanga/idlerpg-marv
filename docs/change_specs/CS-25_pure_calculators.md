# CS-25: Pure-ify calculators

**Severity:** Medium
**Category:** Refactoring — separation of concerns
**Dependencies:** CS-23 (PlayerRepository — so callers handle online-state
mutation instead of `PenaltyEngine.ApplyPenalty`)

## Problem

`PenaltyEngine` both calculates penalties and mutates player state (updating
penalty counters, TTL, and online status). This combines a pure computation
with side effects, making the penalty logic hard to test without inspecting
player mutations. Similarly, `ItemEngine` mixes pure calculations (`ItemSum`,
`BotItemSum`) with instance state (`_botNick`) and is stored on `GameState`
rather than injected directly.

## Required changes

### `src/Engine/PenaltyEngine.cs` → rename to `PenaltyCalculator.cs`

- Rename class to `PenaltyCalculator`.
- **Remove `ApplyPenalty()`** — this method calculates a penalty, adds it
  to the player's TTL and category counter, and sets the player offline.
  All of that mutation moves to the callers.
- Keep only `CalculatePenalty(PenaltyType, int level, int messageLength)`.
  This is already a pure function.

### Caller updates — inline the mutation

Each caller that currently calls `_state.PenaltyEngine.ApplyPenalty(player, type)`
must now do:

```csharp
var pen = _penaltyCalc.CalculatePenalty(type, player.Level);
player.Next += pen;
player.PenXxx += pen;   // category-specific counter
player.Online = false;  // for quit/part/kick/logout only
```

Or, if using `PlayerRepository` (CS-23): `_repo.SetOffline(name)` for
the online-state change.

Affected call sites:
- `Handlers/ChannelEventHandlers.cs` — `HandleQuit` (PenQuit),
  `HandlePart` (PenPart), `HandleKick` (PenKick), `CheckSplits` (PenQuit)
- `Handlers/PlayerCommandHandlers.cs` — `HandleLogout` (PenLogout)
- `Handlers/MessagePenaltyHandler.cs` — `HandleChannelMessage` /
  `HandleChannelNotice` (PenMesg)
- `Engine/QuestEngine.cs` — `QuestPenCheck` (PenQuest)

### `src/Engine/ItemEngine.cs` → rename to `ItemCalculator.cs`

- Rename class to `ItemCalculator`.
- Make all methods static where possible:
  - `ItemSum(Player, bool forBattle)` — currently instance method because
    it uses `_botNick`. Change to accept `botNick` as a parameter.
  - `BotItemSum(players)` — currently uses `_botNick`. Accept as parameter.
  - `RandomSlot(Random)` — already static.
  - `DowngradeItem(ItemLevel)` — already static.
- The class no longer needs instance state or a constructor.

### `src/GameState.cs`

- Remove `PenaltyEngine` property.
- Remove `ItemEngine` property.
- `LevelCalc` remains (it is already pure and stateless; it can move to
  direct injection later in CS-34).

### Dependency updates

All classes that currently access `_state.PenaltyEngine` or
`_state.ItemEngine` must receive the calculator directly:

- `Engine/CombatEngine.cs` — uses `ItemEngine.ItemSum`,
  `ItemEngine.BotItemSum`, `ItemEngine.RandomSlot`
- `Engine/EventEngine.cs` — uses `ItemEngine.ItemSum`,
  `ItemEngine.RandomSlot`, `ItemEngine.DowngradeItem`
- `Engine/MovementEngine.cs` — uses `ItemEngine` via `EventEngine`
- `Engine/GameClock.cs` — uses `ItemEngine.DowngradeItem` (in
  `ProcessItems`), `LevelCalc.Ttl`
- `Handlers/PlayerCommandHandlers.cs` — uses `ItemEngine.ItemSum`
  (in `HandleStatus`)
- `Handlers/AdminCommandHandlers.cs` — no direct usage
- `Engine/QuestEngine.cs` — uses `LevelCalc.PenaltyTtl`

Since `ItemCalculator` methods are now static, callers just call
`ItemCalculator.ItemSum(player, forBattle, botNick)` directly.

`PenaltyCalculator` is still an instance (it holds `_rpBase`,
`_limitPen`, etc.) and is passed via constructor.

### Tests

- Rename `tests/Engine/PenaltyEngineTests.cs` →
  `PenaltyCalculatorTests.cs`. Remove any tests that assert on player
  mutation (those now test the callers).
- Rename `tests/Engine/ItemEngineTests.cs` → `ItemCalculatorTests.cs`.
  Update calls to pass `botNick` explicitly.
- Existing handler tests may need updating to verify that callers
  correctly apply penalties (increment counters, adjust TTL, set offline).
