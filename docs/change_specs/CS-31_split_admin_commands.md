# CS-31: Split `AdminCommandHandlers` into per-command classes

**Severity:** Medium
**Category:** Refactoring — single responsibility
**Dependencies:** CS-20 (IChannelMessenger), CS-21 (PasswordService),
CS-23 (PlayerRepository), CS-24 (persistence interfaces)

## Problem

`AdminCommandHandlers` (622 lines) contains 24 commands in a single class.
Every command repeats the same admin-access check pattern. The class
receives `EventEngine`, `CombatEngine`, `IPlayerStore`, and an `Action?
onRehash` callback — dependencies that are each used by only one or two of
the 24 commands.

## Required changes

### New files

Create one file per command under `src/Commands/Admin/`:

| File | Source method | Notes |
|------|-------------|-------|
| `DelCommand.cs` | `HandleDel` | |
| `DeloldCommand.cs` | `HandleDelold` | Uses IGameClock |
| `MkadminCommand.cs` | `HandleMkadmin` | Owner check |
| `DeladminCommand.cs` | `HandleDeladmin` | Owner check |
| `HogCommand.cs` | `HandleHog` | Calls EventEngine.HandOfGod |
| `ChpassCommand.cs` | `HandleChpass` | Uses PasswordService |
| `ChuserCommand.cs` | `HandleChuser` | |
| `ChclassCommand.cs` | `HandleChclass` | |
| `PushCommand.cs` | `HandlePush` | |
| `PauseCommand.cs` | `HandlePause` | |
| `SilentCommand.cs` | `HandleSilent` | |
| `BackupCommand.cs` | `HandleBackup` | Uses DatabaseBackup |
| `ReloaddbCommand.cs` | `HandleReloaddb` | Uses IPlayerStore |
| `DieCommand.cs` | `HandleDie` | Uses IPlayerStore, IBot |
| `RestartCommand.cs` | `HandleRestart` | Uses IPlayerStore, IBot |
| `JumpCommand.cs` | `HandleJump` | Uses IPlayerStore, IBot |
| `ClearqCommand.cs` | `HandleClearq` | Uses IBot |
| `RehashCommand.cs` | `HandleRehash` | Uses Action callback |
| `IrcCommand.cs` | `HandleIrc` | Uses IBot raw |
| `TopicCommand.cs` | `HandleTopic` | Uses IBot, PlayerRepository |
| `MoveCommand.cs` | `HandleMove` | |
| `PitCommand.cs` | `HandlePit` | Uses CombatEngine |
| `FightCommand.cs` | `HandleFight` | Stub — always "not eligible" |
| `TeleportCommand.cs` | `HandleTeleport` | Stub — always "not eligible" |

Each class has a single `Execute(CommandContext, CancellationToken)` method.

### Admin access check

Every admin command starts with:

```csharp
var nick = ctx.Sender.Nick;
var username = _repo.FindNameByNick(nick);
if (!_repo.IsAdmin(username))
{
    await _messenger.SendToUser(nick, "You don't have access to X.", ct);
    return;
}
```

Options for deduplication:
1. **Helper method in a shared utility** — `AdminGuard.Check(repo,
   messenger, ctx, commandName, ct)` returns `(string? username, bool
   allowed)`.
2. **Base class** — `AdminCommand` with a protected `CheckAccess` method.
3. **Inline** — just duplicate the 5-line check. It's short and explicit.

Recommendation: option 1 or 3. A base class adds inheritance for minimal
gain. A static helper keeps things flat.

### Files to delete

- `src/Handlers/AdminCommandHandlers.cs`

### `src/IdleRpgPlugin.cs`

Construct each admin command class and wire the `[OnCommand]` methods.
Same pattern as CS-30 — the plugin has one delegate method per command.

### Tests

- Move/split `tests/Handlers/AdminCommandHandlerTests.cs` into per-command
  test files under `tests/Commands/Admin/`.
- Each test class only sets up the dependencies its command needs.
- Stub commands (`FightCommand`, `TeleportCommand`) get minimal tests
  verifying the "not eligible" response.
