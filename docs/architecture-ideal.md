# Idealized Architecture

This document describes an idealized architecture for the IdleRPG plugin, optimized for maintainability, readability, and understandability. Each section notes differences from the current implementation where they exist.

## Design Principles

1. **Single responsibility** — each class does one thing and can be understood in isolation.
2. **Explicit dependencies** — no class reaches through a god object to find what it needs.
3. **Testability** — game logic is pure functions over data where possible; I/O is at the edges.
4. **Discoverability** — a new contributor can find where behavior lives by following the type system.

## High-Level Structure

```
IdleRpgPlugin (thin Marv adapter, no logic)
    │
    ├── Services/
    │   ├── IChannelMessenger          (channel/user messaging abstraction)
    │   ├── IPlayerRepository          (player lookup and mutation)
    │   └── IGameClock                 (time provider, testable)
    │
    ├── Commands/
    │   ├── RegisterCommand
    │   ├── LoginCommand
    │   ├── ...one class per command
    │   └── Admin/
    │       ├── DelCommand
    │       ├── PushCommand
    │       └── ...
    │
    ├── Events/
    │   ├── JoinHandler
    │   ├── QuitHandler
    │   ├── MessagePenaltyHandler
    │   └── NetsplitTracker
    │
    ├── Engine/
    │   ├── LevelCalculator            (pure, no state)
    │   ├── PenaltyCalculator          (pure, no state)
    │   ├── ItemCalculator             (pure, no state)
    │   ├── DurationFormatter          (pure, static — unchanged)
    │   ├── CombatResolver             (pure combat roll logic)
    │   ├── GameTick                   (orchestrator, replaces GameClock)
    │   ├── RandomEventRunner
    │   ├── MovementSimulator
    │   └── QuestManager
    │
    ├── Models/
    │   ├── Player
    │   ├── ItemLevel                  (unchanged)
    │   ├── ItemSlot                   (unchanged)
    │   ├── Alignment                  (unchanged)
    │   ├── MapItem                    (unchanged)
    │   ├── Quest
    │   └── CombatResult               (new — result value type)
    │
    ├── Persistence/
    │   ├── IPlayerStore               (interface)
    │   ├── TsvPlayerStore             (implementation)
    │   ├── IItemStore                 (interface)
    │   ├── TsvItemStore               (implementation)
    │   └── BackupService
    │
    └── Security/
        └── PasswordService            (hash + verify, extracted)
```

### Difference from current

The current codebase has 4 handler/engine files that each contain multiple responsibilities (e.g., `PlayerCommandHandlers` has 11 commands, password hashing, and input validation in a single 500-line file). The idealized structure splits these into one-class-per-command and extracts cross-cutting concerns into services.

---

## 1. Services Layer (new)

### IChannelMessenger

```csharp
public interface IChannelMessenger
{
    Task SendToChannel(string text, CancellationToken ct);
    Task SendToUser(string nick, string text, CancellationToken ct);
    Task NoticeUser(string nick, string text, CancellationToken ct);
    Task LogAndSendToChannel(string text, CancellationToken ct);
}
```

**Difference from current:** Every engine and handler class independently defines its own `ChanMsg()`, `LoggedChanMsg()`, `Notice()`, and `Privmsg()` helper methods — the same silent-mode check (`_state.SilentMode & 1) != 0`) is copy-pasted across `CombatEngine`, `EventEngine`, `MovementEngine`, `QuestEngine`, `GameClock`, `ChannelEventHandlers`, `MessagePenaltyHandler`, and `PlayerCommandHandlers`. A single `IChannelMessenger` implementation eliminates this duplication and centralizes silent-mode logic.

### IPlayerRepository

```csharp
public interface IPlayerRepository
{
    Player? FindByNick(string nick);
    Player? FindByName(string name);
    bool Exists(string name);
    bool IsAdmin(string? name);
    IReadOnlyCollection<Player> OnlinePlayers { get; }
    void Add(Player player);
    void Remove(string name);
}
```

**Difference from current:** Player lookups are scattered across the codebase. `GameState.FindUser()` does a linear scan of all players on every call. The handlers frequently repeat the pattern `var username = _state.FindUser(nick); if (username is null) { reply; return; }`. A repository interface consolidates this and could add an index for O(1) nick lookups.

### IGameClock

```csharp
public interface IGameClock
{
    long Now();
}
```

**Difference from current:** `GameState.Now()` is a static method calling `DateTimeOffset.UtcNow`, making it impossible to control time in tests. An injectable clock enables deterministic testing of time-dependent logic (level progression, quest timers, item degradation, split expiry).

---

## 2. Commands Layer (restructured)

Each command becomes its own class implementing a common interface:

```csharp
public interface ICommand
{
    Task Execute(CommandContext ctx, CancellationToken ct);
}
```

Example:

```
Commands/
    RegisterCommand.cs      (~60 lines: validation + player creation)
    LoginCommand.cs         (~40 lines)
    LogoutCommand.cs        (~15 lines)
    ...
    Admin/
        DelCommand.cs
        PushCommand.cs
        ...
```

### Difference from current

- **`PlayerCommandHandlers`** (501 lines) contains 11 commands, password hashing logic, control-code validation, and salt generation — all in one class. In the idealized version, each command is its own file, password handling moves to `PasswordService`, and validation helpers move to a small static utility.
- **`AdminCommandHandlers`** (622 lines) contains 24 commands in one class. Splitting to one-per-file makes each command independently readable without scrolling past 20 unrelated methods.
- **`IdleRpgPlugin`** (308 lines) is almost entirely boilerplate — 40+ one-liner methods that each delegate to a handler. With a command-per-class approach, the plugin could use reflection or a registry to auto-discover commands, reducing it to ~30 lines.

---

## 3. Events Layer (restructured)

Each IRC event handler becomes its own class:

```
Events/
    JoinHandler.cs          (channel join + auto-login + split rejoin)
    QuitHandler.cs          (quit penalty + split detection)
    PartHandler.cs          (part penalty)
    KickHandler.cs          (kick penalty)
    NickChangeHandler.cs    (nick penalty + OnChan update)
    MessagePenaltyHandler.cs (message penalty + advert ban)
    NetsplitTracker.cs      (split tracking, expiry — extracted from ChannelEventHandlers)
```

### Difference from current

`ChannelEventHandlers` (276 lines) mixes five different event handlers with netsplit tracking logic and a WHO-based auto-login flow. Splitting by event type makes each handler self-contained. `NetsplitTracker` becomes a focused class that only manages the split dictionary and expiry, rather than being interleaved with join/quit handling.

---

## 4. Engine Layer (refined)

### Pure calculators (extract logic from state)

The current `PenaltyEngine` both calculates and applies penalties (mutating the player). Split into:

- **`PenaltyCalculator`** — pure function: `(PenaltyType, level, messageLength) → seconds`. No state mutation.
- Penalty application stays in the event handlers that call it, making the mutation explicit at the call site.

Similarly, **`ItemEngine`** currently mixes pure calculation (`ItemSum`) with state mutation (item exchange, map drops). Split into:

- **`ItemCalculator`** — pure: `ItemSum()`, `BotItemSum()`, `RandomSlot()`, `DowngradeItem()`.
- Item exchange/drop logic moves to the callers or to a thin `ItemExchanger` that takes explicit dependencies.

**`LevelCalculator`** and **`DurationFormatter`** are already pure and need no changes.

### Difference from current

The current engines (`CombatEngine`, `EventEngine`, `MovementEngine`) each take `GameState`, `IdleRpgConfig`, and `IBot`, then reach into `GameState` for `Players`, `Rng`, `ItemEngine`, `ModLog`, etc. This means every engine has implicit access to all game state — you can't tell from the constructor what subset of state it actually touches.

In the idealized version, engines receive only what they need:

```csharp
// Current
public CombatEngine(GameState state, IdleRpgConfig config, IBot bot)

// Idealized
public CombatResolver(ItemCalculator items, Random rng)
```

### CombatResolver (replaces CombatEngine)

The current `CombatEngine` (219 lines) mixes three concerns: combat math, IRC messaging, and player mutation. Separate into:

- **`CombatResolver`** — pure logic: given two item sums and a random seed, return a `CombatResult` (winner, time gained/lost, critical strike, item stolen). No I/O.
- **`CombatResult`** — value type describing the outcome.
- The caller (GameTick, MovementSimulator) applies the result to player state and sends messages.

This makes combat outcomes testable without mocking `IBot`.

### RandomEventRunner (replaces EventEngine)

`EventEngine` (468 lines) is the largest engine. It mixes event text loading, random selection, player mutation, item exchange, map item drops, and IRC messaging. Break into:

- **`EventTextLoader`** — loads calamity/godsend texts from file. Currently embedded in `EventEngine.LoadEvents()`.
- **`RandomEventRunner`** — orchestrates which events fire. Currently in `GameClock.TriggerRandomEvents()`.
- Individual event methods (HandOfGod, Calamity, etc.) become smaller, focused methods or classes that take explicit inputs and return results rather than directly mutating state and sending messages.

### MovementSimulator (replaces MovementEngine)

`MovementEngine` (216 lines) duplicates the movement + collision + item-pickup loop between `MoveAllPlayers` and `MoveWithQuest` (~50 lines of near-identical code). Extract the common loop:

```csharp
// Move a player one step, return new position
static (int X, int Y) Step(int x, int y, int mapX, int mapY, Random rng);

// Check for collision at position, return opponent if any
string? CheckCollision(positions, posKey);
```

### QuestManager (replaces QuestEngine)

Largely unchanged in responsibilities but receives `IGameClock` instead of calling `GameState.Now()`, and uses `IChannelMessenger` instead of its own `ChanMsg()` helper.

---

## 5. Models (minor changes)

### CombatResult (new)

```csharp
public readonly record struct CombatResult(
    string Winner,
    string Loser,
    long TimeChange,
    CriticalStrike? CriticalStrike,
    ItemSteal? ItemSteal);
```

**Difference from current:** Combat outcomes are currently computed and applied inline within `CombatEngine` methods, interleaved with message formatting. A result type separates "what happened" from "tell the channel about it."

### Quest

Add an `enum QuestState { Inactive, Stage1, Stage2 }` to replace the current combination of `IsActive` (derived from `Questers.Count > 0`) and `Stage` (integer). The current representation allows invalid states (e.g., `Stage = 2` with empty `Questers`).

---

## 6. Persistence (add interfaces)

```csharp
public interface IPlayerStore
{
    Dictionary<string, Player> Load();
    void Save(Dictionary<string, Player> players);
}

public interface IItemStore
{
    Dictionary<string, List<MapItem>> Load(long currentTime);
    void Save(Dictionary<string, List<MapItem>> items);
}
```

**Difference from current:** `PlayerDatabase` and `ItemDatabase` are static classes with static methods that take file paths as parameters. This works but makes the persistence format impossible to swap and hard to test without touching the filesystem. Wrapping them behind interfaces allows:
- In-memory implementations for tests (currently tests must write temp files or mock around static calls)
- Future migration to a real database without touching game logic

---

## 7. Security (extract from handlers)

```csharp
public interface IPasswordService
{
    string Hash(string password);
    bool Verify(string password, string storedHash);
}
```

**Difference from current:** Password hashing (`HashPassword`, `VerifyPassword`, `GenerateSalt`, `UnixCrypt`) lives inside `PlayerCommandHandlers` as `internal static` methods. This is a cross-cutting security concern that doesn't belong in a command handler. `DESCrypt` (the P/Invoke wrapper) would become an implementation detail of `PasswordService`.

---

## 8. GameState (eliminated)

The current `GameState` class is a god object — it holds all mutable state (players, map items, quest, channel tracking, splits, counters, RNG) plus references to three engine instances (`LevelCalc`, `PenaltyEngine`, `ItemEngine`) and a `ModifierLog`. Every handler and engine receives it, giving everything implicit access to everything.

In the idealized version, `GameState` is dissolved:

| Current `GameState` field | Idealized location |
|---|---|
| `Players` | `IPlayerRepository` |
| `MapItems` | `IItemStore` or a dedicated `MapItemCollection` |
| `Quest` | `QuestManager` (owns its own state) |
| `OnChan` | `ChannelTracker` service |
| `Splits` / `PrevOnline` | `NetsplitTracker` service |
| `PauseMode` / `SilentMode` | `IdleRpgConfig` (they're runtime config) |
| `Bans` | `BanTracker` service |
| `RpReport` / `OldRpReport` / `LastTime` | `GameTick` (internal bookkeeping) |
| `Rng` | Injected `Random` where needed |
| `LevelCalc` / `PenaltyEngine` / `ItemEngine` | Injected directly where needed |
| `ModLog` | Injected via `IChannelMessenger.LogAndSendToChannel` |

This is the single largest structural change. The benefit: when reading any class, its constructor tells you exactly what state it can access. No class can silently reach into unrelated state.

---

## 9. Plugin Entry Point (simplified)

```csharp
public class IdleRpgPlugin : MarvPlugin
{
    [OnInterval(Seconds = 3)]
    public Task OnGameTick(CancellationToken ct) => _gameTick.Tick(ct);

    // Commands and events discovered via reflection/registry
    // — no 40-method boilerplate
}
```

**Difference from current:** `IdleRpgPlugin` is 308 lines, of which ~260 are one-liner delegate methods (`OnRegister` → `_playerCommands.HandleRegister`, etc.). With a command registry, these disappear. If Marv's attribute system requires explicit methods, a source generator could emit them.

---

## Summary of Differences

| Aspect | Current | Idealized |
|---|---|---|
| God object | `GameState` holds all state + engine refs | Dissolved into focused services |
| Messaging | `ChanMsg()` copy-pasted in 8 classes | Single `IChannelMessenger` |
| Time | `GameState.Now()` static, untestable | Injectable `IGameClock` |
| Commands | 2 handler classes (501 + 622 lines) | One class per command |
| Combat | Logic + I/O + mutation interleaved | Pure `CombatResolver` → `CombatResult` |
| Events | 468-line engine doing everything | Split into loader, runner, result types |
| Movement | Duplicated loop for quest/non-quest | Shared step logic, quest as modifier |
| Password | Embedded in `PlayerCommandHandlers` | Dedicated `PasswordService` |
| Persistence | Static classes, no interfaces | Interface-backed, swappable |
| Player lookup | Linear scan, repeated null-check pattern | `IPlayerRepository` with indexed lookup |
| Plugin | 308 lines of boilerplate delegates | Auto-discovered, ~30 lines |
| Engine deps | `(GameState, Config, IBot)` everywhere | Only the specific fields/services needed |
