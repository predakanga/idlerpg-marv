# CS-23: Extract `PlayerRepository`

**Severity:** Medium
**Category:** Refactoring — GameState decomposition
**Dependencies:** CS-22 (fewer GameState fields to work around)

## Problem

Player data access is scattered across the codebase. Every handler and
engine reaches into `_state.Players` — a raw `Dictionary<string, Player>` —
for lookups, mutations, and queries. `GameState.FindUser()` does a linear
O(n) scan of all players on every call, and the null-check-then-return
pattern is repeated in nearly every command handler.

There is no encapsulation of the player collection: any class can add,
remove, or iterate players freely. Nick-to-character lookups are
inefficient and cannot be optimized without changing every call site.

## Required changes

### New files

#### `src/Services/PlayerRepository.cs`

Concrete class wrapping the player dictionary with indexed lookups:

```csharp
public sealed class PlayerRepository
{
    // Primary storage
    private Dictionary<string, Player> _players;

    // Secondary index: lowercase nick → character name (online only)
    private readonly Dictionary<string, string> _nickIndex;

    // Nullable indexer — the single lookup-by-name method.
    // Replaces the old FindByName / TryGet / Exists / throwing indexer
    // with one unified access point. Returns null when no player exists
    // with the given name. Call sites that know the player exists use
    // the null-forgiving operator: repo[name]!
    public Player? this[string name] { get; }

    // O(1) nick lookup, replacing GameState.FindUser()'s O(n) scan.
    // Callers that need the character name use player.Name.
    public Player? FindByNick(string nick);

    // Case-insensitive existence check (registration validation only)
    public bool ExistsCaseInsensitive(string name);

    // Mutation
    public void Add(Player player);
    public void Remove(string name);

    // Online state (maintains nick index)
    public void SetOnline(string name, string nick, string userHost);
    public void SetOffline(string name);
    public void UpdateNick(string name, string newNick, string newUserHost);

    // Queries
    public IEnumerable<Player> All { get; }
    public IEnumerable<Player> OnlinePlayers { get; }
    public int Count { get; }
    public int OnlineCount { get; }

    // Bulk operations (persistence)
    public void ReplaceAll(Dictionary<string, Player> players);
    public Dictionary<string, Player> ToDictionary();
}
```

`SetOnline` / `SetOffline` / `UpdateNick` maintain the secondary nick
index. This replaces the O(n) linear scan in `FindUser()` with O(1)
dictionary lookup.

**Removed methods** (compared to earlier draft):

- `FindNameByNick` — use `FindByNick(nick)?.Name` instead.
- `FindByName` / `TryGet` / `Exists` — merged into the nullable indexer.
- `IsAdmin` — callers already have the `Player` object from `FindByNick`
  or the indexer; use `player?.IsAdmin ?? false` directly.

### `src/GameState.cs`

- Remove `Players` dictionary property.
- Remove `FindUser()` method.
- Remove `HasAccess()` method.
- Add `public required PlayerRepository Players { get; init; }`.

Initially, callers access the repository through `_state.Players`. In
later specs (CS-34), when `GameState` is dissolved, the repository is
injected directly.

### Call site updates — handlers

Each handler currently does:
```csharp
var username = _state.FindUser(nick);
if (username is null) { reply; return; }
var player = _state.Players[username];
```

This becomes:
```csharp
var player = _state.Players.FindByNick(nick);
if (player is null) { reply; return; }
```

For admin checks:
```csharp
if (!(_state.Players.FindByNick(nick)?.IsAdmin ?? false)) { ... }
```

For admin commands that look up a target player by name:
```csharp
// Before:
if (!_state.Players.ContainsKey(ctx.Args[0])) { error; return; }
_state.Players[ctx.Args[0]].IsAdmin = true;

// After:
if (_state.Players[ctx.Args[0]] is not { } target) { error; return; }
target.IsAdmin = true;
```

Affected handlers:
- `PlayerCommandHandlers` — every method (`HandleRegister`,
  `HandleLogin`, `HandleLogout`, `HandleWhoami`, `HandleNewpass`,
  `HandleAlign`, `HandleRemoveme`, `HandleQuest`, `HandleStatus`,
  `HandleHelp`, `HandleInfo`)
- `AdminCommandHandlers` — every method (24 commands)
- `ChannelEventHandlers` — `HandleQuit`, `HandlePart`, `HandleNickChange`,
  `HandleKick`, `AutoLoginFromWho`
- `MessagePenaltyHandler` — `ApplyMessagePenalty`

### Call site updates — engines

- `Engine/GameClock.cs` — `_state.Players.Values.Count(p => p.Online)` →
  `_state.Players.OnlineCount`; iteration in `ProcessLevels` and
  `PeriodicTasks` uses `_state.Players.All` or `_state.Players.OnlinePlayers`.
- `Engine/CombatEngine.cs` — `_state.Players[name]` → `_state.Players[name]!`
  (nullable indexer, null-forgiving since player is known to exist);
  `_state.Players.Keys.Where(...)` → `_state.Players.OnlinePlayers` with filter.
- `Engine/EventEngine.cs` — `_state.Players.Values.Where(p => p.Online)` →
  `_state.Players.OnlinePlayers`.
- `Engine/MovementEngine.cs` — `_state.Players.TryGetValue(q, out var qp)` →
  `_state.Players[q] is { } qp`; player iteration via `All`.
- `Engine/QuestEngine.cs` — `_state.Players.TryGetValue(name, out var p)` →
  `_state.Players[name] is { } p`.

### Call site updates — persistence

- `PlayerDatabase.Load` returns `Dictionary<string, Player>` — the
  repository's constructor or `ReplaceAll` accepts this.
- `PlayerDatabase.Save` takes `Dictionary<string, Player>` — call
  `_state.Players.ToDictionary()`.

### `src/IdleRpgPlugin.cs`

Construct `PlayerRepository` with the loaded player dictionary. The
`SnapshotOnlinePlayers` call (CS-22's `NetsplitTracker`) iterates
`_state.Players.OnlinePlayers`.

### Online state maintenance

The following operations currently set `player.Online` / `player.Nick`
directly. They must go through `SetOnline` / `SetOffline` / `UpdateNick`
to maintain the nick index:

- `PlayerCommandHandlers.HandleRegister` — `SetOnline`
- `PlayerCommandHandlers.HandleLogin` — `SetOnline`
- `PlayerCommandHandlers.HandleLogout` — `SetOffline`
- `ChannelEventHandlers.HandleJoin` (split rejoin, auto-login) — `SetOnline`
- `ChannelEventHandlers.HandleQuit` — `SetOffline` (via `PenaltyEngine`)
- `ChannelEventHandlers.HandlePart` — `SetOffline` (via `PenaltyEngine`)
- `ChannelEventHandlers.HandleKick` — `SetOffline` (via `PenaltyEngine`)
- `ChannelEventHandlers.HandleNickChange` — `UpdateNick`
- `ChannelEventHandlers.AutoLoginFromWho` — `SetOnline`
- `NetsplitTracker.SnapshotOnlinePlayers` — `SetOffline` in bulk

**Note:** `PenaltyEngine.ApplyPenalty` currently sets `player.Online = false`
directly. After CS-25 removes mutation from `PenaltyCalculator`, the
callers handle this — they should call `repository.SetOffline(name)`.

### Tests

- `tests/Services/PlayerRepositoryTests.cs`:
  - Indexer returns `Player` for existing name, `null` for missing name.
  - `FindByNick` returns correct player after `SetOnline`.
  - `FindByNick` returns `null` after `SetOffline`.
  - `UpdateNick` updates the nick index.
  - `Add` / `Remove` maintain consistency.
  - `ExistsCaseInsensitive` works.
  - `OnlinePlayers` / `OnlineCount` are correct.
  - `All` returns all players (as `IEnumerable<Player>`).
