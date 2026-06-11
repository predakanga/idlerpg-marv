# CS-20: Extract `IChannelMessenger`

**Severity:** Medium
**Category:** Refactoring — deduplication
**Dependencies:** None

## Problem

Eight classes independently define private `ChanMsg()`, `LoggedChanMsg()`,
`Privmsg()`, and/or `Notice()` helper methods. Each duplicates the same
silent-mode bitmask check (`(_state.SilentMode & 1) != 0`). Changes to
messaging semantics (e.g., adding rate limiting or a different silent-mode
level) would require editing every copy.

Classes with duplicated helpers:
- `CombatEngine` — `ChanMsg`, `LoggedChanMsg`
- `EventEngine` — `ChanMsg`, `LoggedChanMsg`, `Notice`
- `MovementEngine` — `ChanMsg`, `LoggedChanMsg`
- `QuestEngine` — `ChanMsg`, `LoggedChanMsg`
- `GameClock` — `ChanMsg`
- `PlayerCommandHandlers` — `ChanMsg`, `Privmsg`, `Notice`
- `AdminCommandHandlers` — `ChanMsg`, `Privmsg`
- `ChannelEventHandlers` — `ChanMsg`

## Required changes

### New files

#### `src/Models/SilentModeFlags.cs`

```csharp
/// <summary>
/// Controls which categories of IRC output are suppressed.
/// </summary>
[Flags]
public enum SilentModeFlags
{
    None = 0,
    Channel = 1,
    Private = 2,
    All = Channel | Private,
}
```

All raw bitmask checks (`(silentMode & 1) != 0`, etc.) and the `int`
storage type are replaced by this enum throughout the codebase:

- `GameState.SilentMode` — change type from `int` to `SilentModeFlags`.
- `IdleRpgConfig.SilentMode` — same.
- `AdminCommandHandlers.HandleSilent` — parse the integer argument with
  `(SilentModeFlags)mode` after validating range 0–3, and display with
  `(int)_state.SilentMode` so output still matches the original Perl bot.

#### `src/Services/IChannelMessenger.cs`

```csharp
public interface IChannelMessenger
{
    Task SendToChannel(string text, CancellationToken ct);
    Task SendToUser(string nick, string text, CancellationToken ct);
    Task NoticeUser(string nick, string text, CancellationToken ct);
    Task LogAndSendToChannel(string text, CancellationToken ct);
}
```

#### `src/Services/ChannelMessenger.cs`

Implementation taking `IBot`, `IdleRpgConfig`, and `ModifierLog`. The
silent-mode check lives here once, using the `SilentModeFlags` enum:

- `SendToChannel` — suppressed when `silentMode.HasFlag(SilentModeFlags.Channel)`.
- `SendToUser` — suppressed when `silentMode.HasFlag(SilentModeFlags.Private)`.
  (Currently no class checks this flag, but the original Perl bot does;
  including it here is forward-compatible.)
- `NoticeUser` — same suppression as `SendToUser`.
- `LogAndSendToChannel` — appends to `ModifierLog`, then calls
  `SendToChannel`.

The `silentMode` value is read from `GameState.SilentMode` (or wherever it
lives at this point in the refactoring — it may still be on `GameState` or
may have moved to config).

### File modifications

For each of the 8 classes listed above:

1. Add `IChannelMessenger` to the constructor parameters.
2. Remove the private `ChanMsg()` / `LoggedChanMsg()` / `Privmsg()` /
   `Notice()` methods.
3. Replace calls:
   - `ChanMsg(text, ct)` → `_messenger.SendToChannel(text, ct)`
   - `LoggedChanMsg(text, ct)` → `_messenger.LogAndSendToChannel(text, ct)`
   - `Privmsg(nick, text, ct)` → `_messenger.SendToUser(nick, text, ct)`
   - `Notice(nick, text, ct)` → `_messenger.NoticeUser(nick, text, ct)`

### `src/Engine/ModifierLog.cs`

No changes to the class itself, but it is no longer stored on `GameState`.
It becomes a dependency of `ChannelMessenger` only.

### `src/GameState.cs`

Remove the `ModLog` property. It is now owned by `ChannelMessenger`.

### `src/IdleRpgPlugin.cs`

Construct `ChannelMessenger` and pass it to all engines and handlers.

### Tests

- Add `tests/TestChannelMessenger.cs` — captures all messages sent for
  assertion. Implements `IChannelMessenger`.
- Verify that `SendToChannel` respects silent mode.
- Verify that `LogAndSendToChannel` both logs and sends.
- Update existing handler/engine tests to use the test messenger.
