# CS-24: Interface-wrap persistence

**Severity:** Low
**Category:** Refactoring — testability
**Dependencies:** None

## Problem

`PlayerDatabase` and `ItemDatabase` are static classes with static methods
that take file paths as parameters. This makes the persistence format
impossible to swap and hard to test without touching the filesystem. Every
caller must know the file path and call the static methods directly.

## Required changes

### New files

#### `src/Persistence/IPlayerStore.cs`

```csharp
public interface IPlayerStore
{
    Dictionary<string, Player> Load();
    void Save(Dictionary<string, Player> players);
}
```

#### `src/Persistence/IItemStore.cs`

```csharp
public interface IItemStore
{
    Dictionary<string, List<MapItem>> Load(long currentTime);
    void Save(Dictionary<string, List<MapItem>> items);
}
```

#### `src/Persistence/TsvPlayerStore.cs`

Instance wrapper holding the file path. Delegates to existing
`PlayerDatabase.Load(path)` / `PlayerDatabase.Save(path, players)`.

#### `src/Persistence/TsvItemStore.cs`

Instance wrapper holding the file path. Delegates to existing
`ItemDatabase.Load(path, currentTime)` / `ItemDatabase.Save(path, items)`.

### Existing files — no changes

`PlayerDatabase.cs` and `ItemDatabase.cs` remain as static utility classes.
They are now implementation details of the `Tsv*Store` wrappers.

### `src/IdleRpgPlugin.cs`

- Construct `TsvPlayerStore` and `TsvItemStore` with paths from config.
- Use them for the initial load.
- Pass `IPlayerStore` to `GameClock` and `AdminCommandHandlers`.

### `src/Engine/GameClock.cs`

- Add `IPlayerStore` to constructor.
- `ProcessLevels` — replace `PlayerDatabase.Save(_config.DbFile, ...)` with
  `_playerStore.Save(...)`.
- `PeriodicTasks` — replace `DatabaseBackup.Backup(...)` call. (Backup
  could also be wrapped, but it's a single call site — optional.)

### `src/Handlers/AdminCommandHandlers.cs`

- Add `IPlayerStore` to constructor.
- `HandleBackup` — use `DatabaseBackup.Backup` (no change needed here since
  backup is file-level copying, not format-dependent).
- `HandleReloaddb` — replace `PlayerDatabase.Load(...)` with
  `_playerStore.Load()`.
- `HandleDie`, `HandleRestart`, `HandleJump` — replace
  `PlayerDatabase.Save(...)` with `_playerStore.Save(...)`.

### Tests

- `tests/Persistence/TsvPlayerStoreTests.cs` — verify round-trip through
  the wrapper (load → save → load produces same data). Can reuse existing
  `PlayerDatabaseTests` logic.
- For unit tests of engines/handlers, use an in-memory implementation of
  `IPlayerStore` / `IItemStore` to avoid temp files.
