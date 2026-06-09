# CS-02: LOGOUT must trigger quest penalty check

**Audit issue:** #8
**Severity:** HIGH
**Perl ref:** lines 713-720, 2315

## Problem

In Perl, `penalize($username,"logout")` internally calls `questpencheck()`
first (line 2315). The C# `HandleLogout` (PlayerCommandHandlers.cs:220) calls
`PenaltyEngine.ApplyPenalty` directly, which does NOT call `QuestPenCheck`.

All other disconnect paths (quit, part, nick change, kick) in
`ChannelEventHandlers` do call `QuestEngine.QuestPenCheck` before penalizing.
LOGOUT is the exception.

## Required changes

### `src/Handlers/PlayerCommandHandlers.cs`

- `PlayerCommandHandlers` must receive or resolve a `QuestEngine` instance.
- In `HandleLogout`, before the `ApplyPenalty` call on line 231, add:
  `await _questEngine.QuestPenCheck(username, ct);`
- Also set `player.Online = false` and `player.Nick = ""` after penalizing
  (matching the Perl behavior and other disconnect paths).

### Dependency injection

`PlayerCommandHandlers` currently takes `(GameState, IdleRpgConfig, IBot)`.
Add `QuestEngine` as a fourth parameter. Update `IdleRpgPlugin.cs` (line 52)
to pass `questEngine`.

### Tests

- Verify that LOGOUT triggers `QuestPenCheck` before penalty.
- Verify that if the logging-out player is a quester, the quest is failed
  and all questers are penalized.
