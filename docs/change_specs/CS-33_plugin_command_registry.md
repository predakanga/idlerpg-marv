# CS-33: Simplify `IdleRpgPlugin` with a command registry

**Severity:** Low
**Category:** Refactoring — boilerplate reduction
**Dependencies:** CS-30 (split player commands), CS-31 (split admin
commands), CS-32 (split event handlers)

## Problem

`IdleRpgPlugin` (308 lines) is almost entirely boilerplate — 40+ one-liner
methods that each delegate to a handler class. Each method follows the
identical pattern:

```csharp
[OnCommand("name", Prefix = "", DirectOnly = true)]
public Task OnName(CommandContext ctx, CancellationToken ct) =>
    _handler.Execute(ctx, ct);
```

After CS-30 and CS-31, there are 35 command classes. The plugin must wire
each one, but the wiring is pure ceremony.

## Approach

Marv's `[OnCommand]` attribute system requires concrete methods decorated
with the attribute — commands cannot be registered dynamically at runtime.
Therefore, reflection-based auto-discovery is not applicable.

Instead, use a **`CommandRegistry`** dictionary to centralize the mapping
from command name to handler, even though the `[OnCommand]` methods must
still exist. This reduces the constructor from building and storing 35
individual fields to populating a single dictionary.

### Alternative: keep hard-coded

If the registry adds indirection without meaningful benefit (all methods
are still one-liners), this spec can be **deprioritized or skipped**. The
per-command split in CS-30/CS-31 already delivers the main readability
win. The plugin's boilerplate is repetitive but not confusing.

## Required changes (if proceeding)

### New files

#### `src/CommandRegistry.cs`

```csharp
public sealed class CommandRegistry
{
    private readonly Dictionary<string, Func<CommandContext, CancellationToken, Task>> _commands = new();

    public void Register(string name, Func<CommandContext, CancellationToken, Task> handler);
    public Task Execute(string name, CommandContext ctx, CancellationToken ct);
}
```

### `src/IdleRpgPlugin.cs`

Constructor:
1. Build all command instances.
2. Register each in the `CommandRegistry`:
   ```csharp
   _commands.Register("register", _registerCmd.Execute);
   _commands.Register("login", _loginCmd.Execute);
   // ...
   ```

Each `[OnCommand]` method delegates to the registry:
```csharp
[OnCommand("register", Prefix = "", DirectOnly = true)]
public Task OnRegister(CommandContext ctx, CancellationToken ct) =>
    _commands.Execute("register", ctx, ct);
```

This doesn't eliminate the methods (Marv requires them), but it:
- Replaces 35 private fields with one `CommandRegistry`.
- Makes the command→handler mapping scannable in one place.
- Allows future addition of cross-cutting concerns (logging, error
  handling) in the registry's `Execute` method.

### Event handler wiring

Event handlers (`[OnEvent]` methods) stay as direct delegates — there
are only 7 of them and they have different signatures
(`UserJoinedEvent`, `UserQuitEvent`, etc.), so a generic registry doesn't
help.

The `[OnInterval]` tick method stays as-is.

### Tests

- No new tests needed — the registry is a thin dispatch layer.
- Existing integration tests verify that commands reach their handlers.

## Decision point

This spec is **optional**. If the team prefers explicit wiring (one field
per command, one delegate per method) for its debuggability, skip this
spec. The plugin will be longer but fully explicit.
