# CS-30: Split `PlayerCommandHandlers` into per-command classes

**Severity:** Medium
**Category:** Refactoring — single responsibility
**Dependencies:** CS-20 (IChannelMessenger), CS-21 (PasswordService),
CS-23 (PlayerRepository)

## Problem

`PlayerCommandHandlers` (501 lines) contains 11 unrelated commands in a
single class. Each command has different dependencies, but they all share
the same constructor — receiving every dependency that any command needs.
A reader looking at one command must scroll past ten others.

The class also contains `HasControlCodes` and `HasNonPrintable` validation
helpers that are only used by `HandleRegister`.

## Required changes

### New files

Create one file per command under `src/Commands/`:

| File | Source method | Approx lines | Dependencies |
|------|-------------|------|------|
| `RegisterCommand.cs` | `HandleRegister` | 70 | PlayerRepository, PasswordService, IChannelMessenger, ChannelTracker, IdleRpgConfig |
| `LoginCommand.cs` | `HandleLogin` | 50 | PlayerRepository, PasswordService, IChannelMessenger, ChannelTracker, IdleRpgConfig |
| `LogoutCommand.cs` | `HandleLogout` | 15 | PlayerRepository, PenaltyCalculator, IChannelMessenger, QuestEngine |
| `WhoamiCommand.cs` | `HandleWhoami` | 12 | PlayerRepository, IChannelMessenger |
| `NewpassCommand.cs` | `HandleNewpass` | 15 | PlayerRepository, PasswordService, IChannelMessenger |
| `AlignCommand.cs` | `HandleAlign` | 15 | PlayerRepository, IChannelMessenger |
| `RemovemeCommand.cs` | `HandleRemoveme` | 12 | PlayerRepository, IChannelMessenger |
| `QuestCommand.cs` | `HandleQuest` | 20 | PlayerRepository, IChannelMessenger, Quest (state) |
| `StatusCommand.cs` | `HandleStatus` | 25 | PlayerRepository, IChannelMessenger, IdleRpgConfig |
| `HelpCommand.cs` | `HandleHelp` | 10 | PlayerRepository, IChannelMessenger, IdleRpgConfig |
| `InfoCommand.cs` | `HandleInfo` | 30 | PlayerRepository, IChannelMessenger, IdleRpgConfig, IBot |

Each class has a single public `Execute(CommandContext, CancellationToken)`
method containing the logic from the corresponding `Handle*` method.

#### `src/Services/InputValidation.cs`

Extract `HasControlCodes` and `HasNonPrintable` as static methods:

```csharp
internal static class InputValidation
{
    public static bool HasControlCodes(string s);
    public static bool HasNonPrintable(string s);
}
```

Used only by `RegisterCommand`.

### Files to delete

- `src/Handlers/PlayerCommandHandlers.cs`

### `src/IdleRpgPlugin.cs`

Construct each command class and wire the `[OnCommand]` methods to them:

```csharp
[OnCommand("register", Prefix = "", DirectOnly = true)]
public Task OnRegister(CommandContext ctx, CancellationToken ct) =>
    _registerCommand.Execute(ctx, ct);
```

The plugin's structure doesn't change fundamentally — it still has one
method per command. But each method now delegates to a focused,
independently testable class.

### Tests

- Move/split `tests/Handlers/PlayerCommandHandlerTests.cs` into per-command
  test files under `tests/Commands/`:
  - `RegisterCommandTests.cs`
  - `LoginCommandTests.cs`
  - etc.
- Each test file only sets up the dependencies that its command needs,
  making tests faster to read and maintain.
