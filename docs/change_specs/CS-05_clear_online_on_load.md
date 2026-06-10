# CS-05: Clear all Online flags on initial database load — COMPLETED

**Audit issue:** #15
**Severity:** HIGH
**Perl ref:** line 1797
**Status:** Completed

## Problem

Perl forces `online=0` for all players on initial load (not RELOADDB):
`($sock ? $i[8] : 0)` — the online field is only preserved when the socket
is already open (i.e., RELOADDB). The C# `PlayerDatabase.Load` loads the
`Online` field as-is.

If the database was saved while players were online and the bot restarts,
those players appear online without actually being connected — ghost players
who accumulate idle time.

## Required changes

### `src/IdleRpgPlugin.cs`

After loading the player database (line 66), iterate all players and clear
their online state:

```csharp
foreach (var player in _state.Players.Values)
{
    player.Online = false;
    player.Nick = "";
}
```

The RELOADDB admin command (`HandleReloaddb`) should NOT clear online flags,
matching the Perl behavior where the socket is already open.

### Tests

- After initial load, all players have `Online = false`.
- After RELOADDB, online flags are preserved from the file.
