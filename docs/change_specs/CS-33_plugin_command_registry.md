# CS-33: Replace boilerplate wiring with DI and handler groups

**Status:** Done
**Severity:** Low
**Category:** Refactoring — boilerplate reduction
**Dependencies:** CS-30 (split player commands), CS-31 (split admin
commands), CS-32 (split event handlers); Marv v0.6.0 (scoped DI services)

## Problem

`IdleRpgPlugin` (~400 lines) is almost entirely boilerplate:

1. **35 private fields** — one per command/event handler class.
2. **A ~90-line constructor** that manually instantiates every service,
   engine, command, and event handler, threading dependencies by hand.
3. **35 one-liner `[OnCommand]` methods** that each delegate to a handler.
4. **7 one-liner `[OnEvent]` methods** that each delegate to a handler.

The only real logic in the plugin is the 6-line `OnGameTick` method.

## Approach

Marv v0.6.0 introduced connection-scoped DI services. Combined with the
existing `[HandlerGroup]` auto-discovery system, this eliminates all the
boilerplate:

- **`[HandlerGroup]`**: Marv scans the plugin assembly for classes marked
  `[HandlerGroup]` and creates them via `IPluginActivator` (which uses
  `ActivatorUtilities.CreateInstance` — full DI). It then scans them for
  `[OnCommand]`, `[OnEvent]`, `[OnInterval]`, etc. attributes and wires
  them into the dispatch tables automatically.

- **`ConfigureServices`**: Plugins can define a `public static void
  ConfigureServices(IServiceCollection services)` method, called during
  startup before the DI container is built, to register their own services.

- **Scoped vs singleton**: Marv v0.6.0 creates a new `IServiceScope` per
  connection cycle. Services registered as scoped get fresh instances each
  reconnect; singletons persist. `IBot`, `IServerInfo`, and
  `IPluginActivator` are now scoped by default.

### Result

Each command class becomes a `[HandlerGroup]` with `[OnCommand]` directly
on its `Execute` method. Each event handler class becomes a
`[HandlerGroup]` with `[OnEvent]` on its `Handle` method. The DI container
resolves all constructor parameters. `IdleRpgPlugin` shrinks to
`ConfigureServices` + `OnGameTick` + any one-off wiring.

## Service lifetime classification

### Singleton (application-scoped, persist across reconnects)

These are stateless or hold persistent game data that survives reconnects:

| Service | Rationale |
|---------|-----------|
| `PlayerRepository` | Persistent game data; online flags cleared on reconnect via `NetsplitTracker.SnapshotOnlinePlayers` |
| `TsvPlayerStore` / `TsvItemStore` (as `IPlayerStore` / `IItemStore`) | Stateless file I/O |
| `PasswordService` | Stateless |
| `LevelCalculator` | Pure, stateless |
| `PenaltyCalculator` | Pure, stateless |
| `MapItemManager` | Persistent game data |
| `ModifierLog` | Append-only file logger |
| `EventTextLoader` results | Read-once data — register the loaded `EventTexts` struct |
| `Random` | No connection-scoped state |
| `IdleRpgConfig` | Mutable shared config; `RehashCommand` updates via `CopyFrom` |
| `IOptionsMonitor<IdleRpgConfig>` | Already available from Marv's config registration |

### Scoped (connection-scoped, fresh each reconnect)

These hold state that becomes invalid after a disconnect:

| Service | Rationale |
|---------|-----------|
| `ChannelTracker` | Tracks who is currently on the channel; stale after reconnect |
| `NetsplitTracker` | Tracks split state and pre-disconnect snapshot for auto-login |
| `GameClock` | Tick counters (`_lastTime`, `_rpReport`) must reset each connection |
| `QuestEngine` | Owns `Quest` state; quest should restart on reconnect |
| `EventEngine` | Stateless currently, but depends on scoped services; keep scoped for consistency |
| `CombatEngine` | Depends on `IBot` (scoped); must be scoped |
| `MovementEngine` | Depends on `CombatEngine` and `EventEngine` (scoped) |
| `ChannelMessenger` (as `IChannelMessenger`) | Depends on `IBot` (scoped) |
| `SystemGameClock` (as `IGameClock`) | Stateless, but cheap; scoped avoids lifetime mismatch |

**Rule of thumb**: anything that injects `IBot` (scoped) or tracks
connection state must itself be scoped. Anything stateless or holding
persistent game data can be singleton.

## Required changes

### `src/IdleRpgPlugin.cs`

Add a static `ConfigureServices` method to register all game services:

```csharp
public static void ConfigureServices(IServiceCollection services)
{
    // Singletons — persistent game state and stateless services
    services.AddSingleton<IPlayerStore, TsvPlayerStore>();
    services.AddSingleton<IItemStore, TsvItemStore>();
    services.AddSingleton<PlayerRepository>();
    services.AddSingleton<MapItemManager>();
    services.AddSingleton<PasswordService>();
    services.AddSingleton<LevelCalculator>();
    services.AddSingleton<PenaltyCalculator>();
    services.AddSingleton<ModifierLog>();
    services.AddSingleton(sp =>
        EventTextLoader.Load(sp.GetRequiredService<IOptions<IdleRpgConfig>>().Value.EventsFile));
    services.AddSingleton<Random>();

    // Scoped — connection-scoped services
    services.AddScoped<IGameClock, SystemGameClock>();
    services.AddScoped<ChannelTracker>();
    services.AddScoped<NetsplitTracker>();
    services.AddScoped<IChannelMessenger, ChannelMessenger>();
    services.AddScoped<GameClock>();
    services.AddScoped<QuestEngine>();
    services.AddScoped<EventEngine>();
    services.AddScoped<CombatEngine>();
    services.AddScoped<MovementEngine>();
}
```

Most registrations are plain `Add*<T>` calls because the classes accept
`IOptions<IdleRpgConfig>` and resolve their own config values.

The plugin class itself shrinks to:

```csharp
public class IdleRpgPlugin : MarvPlugin
{
    private readonly GameClock _gameClock;
    private readonly QuitHandler _quitHandler;
    private readonly NetsplitTracker _netsplitTracker;
    private readonly PlayerRepository _players;

    public IdleRpgPlugin(
        IBot bot,
        IPluginActivator activator,
        ILoggerFactory loggerFactory,
        GameClock gameClock,
        // QuitHandler needed for CheckSplits() in OnGameTick
        QuitHandler quitHandler,
        NetsplitTracker netsplitTracker,
        PlayerRepository players)
        : base(bot, activator, loggerFactory)
    {
        _gameClock = gameClock;
        _quitHandler = quitHandler;
        _netsplitTracker = netsplitTracker;
        _players = players;

        // Snapshot players that were online in the previous session
        _netsplitTracker.SnapshotOnlinePlayers(_players);
    }

    [OnInterval(Seconds = 3)]
    public async Task OnGameTick(CancellationToken ct)
    {
        _quitHandler.CheckSplits();
        await _gameClock.Tick(ct);
    }
}
```

### Command classes → handler groups

Each command class gains `[HandlerGroup]` on the class and `[OnCommand]`
on its `Execute` method. Example for `LoginCommand`:

```csharp
[HandlerGroup]
public sealed class LoginCommand
{
    // ... existing fields and constructor (unchanged) ...

    [OnCommand("login", Prefix = "", DirectOnly = true)]
    public async Task Execute(CommandContext ctx, CancellationToken ct)
    {
        // ... existing implementation (unchanged) ...
    }
}
```

All 35 command classes follow this pattern. No changes to method bodies.

### Event handler classes → handler groups

Each event handler class gains `[HandlerGroup]` and `[OnEvent]` on its
`Handle` method:

```csharp
[HandlerGroup]
public sealed class JoinHandler
{
    // ... existing fields and constructor (unchanged) ...

    [OnEvent]
    public async Task Handle(UserJoinedEvent evt, CancellationToken ct)
    {
        // ... existing implementation (unchanged) ...
    }
}
```

The `MessagePenaltyHandler` has two `[OnEvent]` methods (one for
`MessageEvent`, one for `NoticeEvent`) — both get the attribute.

### Constructor changes for DI compatibility

Several classes currently take raw config values or file paths. Change
them to accept `IOptions<IdleRpgConfig>` so DI can construct them
directly without factory lambdas.

#### `TsvPlayerStore` / `TsvItemStore`

Change from `string path` to `IOptions<IdleRpgConfig>`, reading the
relevant path property internally. Additionally, `Load` must return an
empty collection if the backing file does not exist (rather than the
caller checking `File.Exists` before calling `Load`). Document this
contract on `IPlayerStore.Load` and `IItemStore.Load`.

#### `PlayerRepository`

Change constructor to accept `IPlayerStore` and `IOptions<IdleRpgConfig>`
and call `store.Load()` itself. Since `Load` now handles missing files,
no `File.Exists` check needed.

#### `MapItemManager`

Change constructor to accept `IItemStore` and `IGameClock`. Since
`IItemStore.Load` now returns `[]` for missing files, no null/existence
check needed.

#### `LevelCalculator` / `PenaltyCalculator`

Change from raw numeric parameters to `IOptions<IdleRpgConfig>`, reading
`RpBase`, `RpStep`, `RpPenStep`, `LimitPen` internally.
`PenaltyCalculator` still takes `LevelCalculator` via DI.

#### `ModifierLog`

Change from `string? path` to `IOptions<IdleRpgConfig>`, reading
`ModsFile` internally.

### Special cases requiring refactoring

#### `RegisterCommand` — `string botNick` parameter

Currently takes a raw `string botNick` which is not DI-injectable. Change
to inject `IOptions<MarvConfiguration>` and read `.Value.Nick`:

```csharp
public RegisterCommand(
    PlayerRepository players,
    IGameClock clock,
    Random rng,
    IOptions<MarvConfiguration> marvConfig,   // was: string botNick
    IdleRpgConfig config,
    IBot bot,
    PasswordService passwords,
    IChannelMessenger messenger,
    ChannelTracker channelTracker)
```

Same change for `QuitHandler`, `NickChangeHandler`, `CombatEngine`, and
`GameClock` — all take `string botNick`.

#### `RegisterCommand` — rate limiter reset

Currently the plugin wires `GameClock.OnTickStarted = _registerCommand.ResetLastReg`.
With handler groups, `RegisterCommand` is created by the DI container, not
the plugin. Two options:

1. **Inject `RegisterCommand` into `GameClock`** and call `ResetLastReg()`
   directly in `Tick()`. This creates a dependency cycle
   (`GameClock` → `RegisterCommand` → ... → `GameClock`?). Avoid.

2. **Use an event or shared flag**: introduce a simple `TickState` scoped
   service with a `ResetPerTick()` method, or just have `RegisterCommand`
   check the clock time itself (comparing `_clock.Now` against the last
   registration time, with a 1-tick cooldown). This is simpler and removes
   the callback entirely.

Recommended: option 2 — `RegisterCommand` self-manages its rate limit
using the clock.

#### `RehashCommand` — `Action? onRehash` callback

Currently takes an `Action` that calls `_config.CopyFrom(_configMonitor.CurrentValue)`.
Change to inject `IOptionsMonitor<IdleRpgConfig>` and `IdleRpgConfig`
directly, and perform the copy in `Execute`:

```csharp
public RehashCommand(
    PlayerRepository players,
    IChannelMessenger messenger,
    IdleRpgConfig config,
    IOptionsMonitor<IdleRpgConfig> configMonitor)
```

#### `InfoCommand` — `RegisterCommand` dependency

Currently injects `RegisterCommand` to access registration count.
Extract the stat into the `PlayerRepository` or a shared counter service
so both classes can access it without a direct dependency.

#### `QuitHandler.CheckSplits()` — called from plugin tick

`CheckSplits()` is called from `OnGameTick`, which lives in the plugin.
The plugin must still inject `QuitHandler` for this. Alternatively, move
`CheckSplits` into `GameClock.Tick()` since `GameClock` can inject
`NetsplitTracker` and `PenaltyCalculator` directly.

#### `NetsplitTracker.SnapshotOnlinePlayers` — called in plugin constructor

This reconnect-boundary logic (snapshot online players, mark offline) must
still run when the scoped services are created. The plugin constructor is
the right place, since it runs once per connection scope. The plugin
injects `NetsplitTracker` and `PlayerRepository` for this.

### `IdleRpgConfig` injection pattern

Most classes currently take `IdleRpgConfig` as a direct object reference.
Since the plugin registers the mutable config object as a singleton, DI
will inject the same instance everywhere. This preserves the current
`CopyFrom`-based rehash behavior. A future improvement could switch to
`IOptionsMonitor<IdleRpgConfig>` throughout, but that's out of scope.

### Tests

- No new test files needed.
- Existing tests use `PluginTestHarness` which manages its own DI
  container. Tests that instantiate command/handler classes directly
  continue to work — `[HandlerGroup]` is just a marker attribute.
- Tests that use `PluginTestHarness` to test the full plugin may need
  updated service registrations if the harness doesn't call
  `ConfigureServices`.

## Files changed

| File | Change |
|------|--------|
| `src/IdleRpgPlugin.cs` | Remove all fields, boilerplate methods; add `ConfigureServices`; keep `OnGameTick` |
| `src/Commands/*.cs` (11 files) | Add `[HandlerGroup]` + `[OnCommand]` on `Execute` |
| `src/Commands/Admin/*.cs` (24 files) | Add `[HandlerGroup]` + `[OnCommand]` on `Execute` |
| `src/Events/*.cs` (5 files) | Add `[HandlerGroup]` + `[OnEvent]` on `Handle` |
| `src/Handlers/MessagePenaltyHandler.cs` | Add `[HandlerGroup]` + `[OnEvent]` on both methods |
| `src/Persistence/TsvPlayerStore.cs` | Accept `IOptions<IdleRpgConfig>`; handle missing file in `Load` |
| `src/Persistence/TsvItemStore.cs` | Accept `IOptions<IdleRpgConfig>`; handle missing file in `Load` |
| `src/Persistence/IPlayerStore.cs` | Document that `Load` returns `[]` if backing store doesn't exist |
| `src/Persistence/IItemStore.cs` | Document that `Load` returns `[]` if backing store doesn't exist |
| `src/Services/PlayerRepository.cs` | Accept `IPlayerStore` + `IOptions<IdleRpgConfig>`; load in constructor |
| `src/Services/MapItemManager.cs` | Accept `IItemStore` + `IGameClock`; load in constructor |
| `src/Engine/LevelCalculator.cs` | Accept `IOptions<IdleRpgConfig>` instead of raw values |
| `src/Engine/PenaltyCalculator.cs` | Accept `IOptions<IdleRpgConfig>` instead of raw values |
| `src/Engine/ModifierLog.cs` | Accept `IOptions<IdleRpgConfig>` instead of raw path |
| `src/Commands/RegisterCommand.cs` | Replace `string botNick` with `IOptions<MarvConfiguration>`; self-manage rate limit |
| `src/Commands/Admin/RehashCommand.cs` | Replace `Action? onRehash` with `IOptionsMonitor<IdleRpgConfig>` |
| `src/Commands/InfoCommand.cs` | Remove `RegisterCommand` dependency; use shared stat |
| `src/Events/QuitHandler.cs` | Replace `string botNick` with `IOptions<MarvConfiguration>` |
| `src/Events/NickChangeHandler.cs` | Replace `string botNick` with `IOptions<MarvConfiguration>` |
| `src/Engine/CombatEngine.cs` | Replace `string botNick` with `IOptions<MarvConfiguration>` |
| `src/Engine/GameClock.cs` | Replace `string botNick` with `IOptions<MarvConfiguration>`; remove `OnTickStarted` callback |
