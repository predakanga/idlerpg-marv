# CS-09: Implement modifier log (clog) writing

**Audit issue:** #18
**Severity:** Medium
**Perl ref:** lines 2285-2295

## Problem

The Perl `clog()` function appends event messages to a modifier log file
(`modsFile`). Many events call `clog()` alongside their channel messages.
The C# port has `IdleRpgConfig.ModsFile` (line 38) but nothing writes to it.

## Perl behavior

`clog($msg)` opens the mods file in append mode and writes a timestamped
line: `"[localtime] $msg\n"`. It is called from: `find_item`, `exchange_item`,
`calamity`, `godsend`, `goodness`, `evilness`, `hog`, `war`, `challenge_opp`,
`team_battle`, `collision_fight`, `penalize`, and others.

## Required changes

### New class or utility method

Create a `ModifierLog` class (or static method) that:
1. Takes the `ModsFile` path from config.
2. Provides an `Append(string message)` method that writes
   `"[yyyy-MM-dd HH:mm:ss] message\n"` to the file in append mode.
3. No-ops if `ModsFile` is empty/null.

### Integration

Add `ModifierLog` as a dependency to `EventEngine`, `CombatEngine`,
`PenaltyEngine` (or wherever channel messages are sent for game events).
Call `ModifierLog.Append()` alongside each `ChanMsg()` call that
corresponds to a Perl `clog()` call.

### Tests

- After a game event, the mods file contains the expected timestamped line.
- With empty `ModsFile`, no file is created.
