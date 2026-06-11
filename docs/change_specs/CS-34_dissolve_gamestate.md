# CS-34: Dissolve `GameState`

**Severity:** Medium
**Category:** Refactoring — god object removal
**Dependencies:** CS-19, CS-20, CS-22, CS-23, CS-25 (all service
extractions and calculator purification must be complete)

## Problem

`GameState` was the central mutable-state container, analogous to the
global `%rps` hash in the original Perl bot. Over the course of
CS-19 through CS-25, its contents have been extracted into focused
services:

| Original field | Extracted to | Spec |
|---|---|---|
| `Players` + `FindUser` + `HasAccess` | `PlayerRepository` | CS-23 |
| `OnChan`, `Bans` | `ChannelTracker` | CS-22 |
| `Splits`, `PrevOnline`, `SnapshotOnlinePlayers` | `NetsplitTracker` | CS-22 |
| `PenaltyEngine` | `PenaltyCalculator` (injected directly) | CS-25 |
| `ItemEngine` | `ItemCalculator` (static) | CS-25 |
| `ModLog` | `ChannelMessenger` (internal) | CS-20 |
| `Clock` / `Now()` | `IGameClock` | CS-19 |

After those specs, `GameState` still holds:
- `Quest` — current quest state
- `MapItems` — items on the map
- `PauseMode` / `SilentMode` — runtime config flags
- `LastReg` / `Registrations` — registration rate limiting
- `RpReport` / `OldRpReport` / `LastTime` — tick bookkeeping
- `PrimNick` — the bot's configured nickname
- `Rng` — shared random number generator
- `LevelCalc` — level calculator instance

This spec relocates each remaining field and deletes `GameState`.

## Required changes

### Field relocation

#### `Quest` → `QuestEngine` / `QuestManager`

The `Quest` object is only accessed by `QuestEngine`, `GameClock`,
`MovementEngine`, and `PlayerCommandHandlers.HandleQuest`. Make
`QuestEngine` the owner of the `Quest` instance and expose it via a
property for the other consumers:

```csharp
public sealed class QuestEngine
{
    public Quest Quest { get; } = new();
    // ...
}
```

Callers that currently read `_state.Quest` receive `QuestEngine`
(or just the `Quest` reference) instead.

#### `MapItems` → `MapItemCollection`

Create a small `src/Services/MapItemCollection.cs` that wraps
`Dictionary<string, List<MapItem>>`:

```csharp
public sealed class MapItemCollection
{
    public List<MapItem>? GetAt(int x, int y);
    public void Add(int x, int y, MapItem item);
    public void RemoveAt(int x, int y, int index);
    public void CleanupEmpty(int x, int y);
    public IEnumerable<(string Key, List<MapItem> Items)> All { get; }
    public void ReplaceAll(Dictionary<string, List<MapItem>> items);
}
```

Consumers: `EventEngine` (drop items), `MovementEngine` (pick up items),
`GameClock` (degrade items), `IdleRpgPlugin` (initial load).

#### `PauseMode` / `SilentMode` → `IdleRpgConfig`

These are runtime-mutable config flags. Add them to `IdleRpgConfig`
as mutable properties (they already exist there as initial values;
just make the runtime mutations target config directly):

- `PAUSE` command sets `_config.PauseMode`.
- `SILENT` command sets `_config.SilentMode`.
- `ChannelMessenger` reads `_config.SilentMode`.
- `GameClock` reads `_config.PauseMode`.

Note: `IdleRpgConfig.CopyFrom()` (REHASH) already copies both fields,
so this works naturally.

#### `LastReg` / `Registrations` → `RegisterCommand`

These are only used in `HandleRegister` (rate limiting) and
`HandleInfo` (stats display). Move them to `RegisterCommand` as
instance fields. `InfoCommand` receives the `RegisterCommand`
instance (or a shared counter object) to read `Registrations`.

#### `RpReport` / `OldRpReport` / `LastTime` → `GameClock`

These are internal bookkeeping for the tick loop. Move them to
`GameClock` as private fields. They are not accessed outside
`GameClock`.

#### `PrimNick` → config or `IBot.Self.Nick`

`PrimNick` is set from `bot.Self.Nick` in the constructor and used for:
- Bot-as-opponent in combat (use `_bot.Self.Nick` or pass from config)
- Nick reclaim attempts (use `_bot.Self.Nick`)
- Netsplit tracking (pass explicitly)

Remove the field; callers use `_config.BotNick` (if added to config)
or `_bot.Self.Nick` directly.

#### `Rng` → injected `Random`

Pass `Random` instances to constructors that need them:
- `CombatEngine`
- `EventEngine`
- `MovementEngine`
- `QuestEngine`
- `GameClock` (for random events)
- `RegisterCommand` (for initial player position)

A single shared `Random` instance is fine (not thread-safe, but the
game tick is single-threaded).

#### `LevelCalc` → injected directly

`LevelCalculator` is used by:
- `PenaltyCalculator` (already receives it in constructor)
- `GameClock` (`Ttl` for level-ups, item degradation)
- `QuestEngine` (`PenaltyTtl` for quest penalties)

Pass `LevelCalculator` directly to those constructors.

### Files to delete

- `src/GameState.cs`

### `src/IdleRpgPlugin.cs`

The constructor becomes the composition root that builds all services
and passes them to each consumer. No more `GameState` object — each
class receives only what it needs.

Approximate constructor shape:

```csharp
var clock = new SystemGameClock();
var config = configMonitor.CurrentValue;
var levelCalc = new LevelCalculator(config.RpBase, config.RpStep, config.RpPenStep);
var penaltyCalc = new PenaltyCalculator(levelCalc, config.RpBase, config.LimitPen);
var rng = new Random();
var playerStore = new TsvPlayerStore(config.DbFile);
var itemStore = new TsvItemStore(config.ItemDbFile);
var repo = new PlayerRepository(playerStore.Load());
var mapItems = new MapItemCollection(itemStore.Load(clock.Now()));
var channelTracker = new ChannelTracker();
var netsplitTracker = new NetsplitTracker();
var messenger = new ChannelMessenger(bot, config, new ModifierLog(config.ModsFile));
var passwords = new PasswordService();
var eventTexts = EventTextLoader.Load(config.EventsFile);
// ... build engines, commands, event handlers
```

### Tests

- Delete `tests/GameStateTests.cs` (tests for `FindUser`, `HasAccess`,
  `SnapshotOnlinePlayers` have moved to `PlayerRepositoryTests` and
  `NetsplitTrackerTests`).
- Verify all existing tests still pass — this is a wiring change, not a
  behavior change.
- `tests/Services/MapItemCollectionTests.cs` — add/get/remove/cleanup
  operations.
