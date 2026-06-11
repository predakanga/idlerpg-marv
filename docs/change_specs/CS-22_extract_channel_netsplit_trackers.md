# CS-22: Extract `ChannelTracker` and `NetsplitTracker`

**Severity:** Medium
**Category:** Refactoring — GameState decomposition
**Dependencies:** None (but benefits from CS-19 for testable time)

## Problem

`GameState` holds four dictionaries for channel/network tracking (`OnChan`,
`Bans`, `Splits`, `PrevOnline`) plus a `SnapshotOnlinePlayers()` method.
These are logically two distinct concerns — channel presence and netsplit
recovery — mixed into the god object. `ChannelEventHandlers` interleaves
five event handlers with netsplit detection and a WHO-based auto-login
flow, making it hard to follow any single concern.

## Required changes

### New files

#### `src/Services/ChannelTracker.cs`

Owns the `OnChan` and `Bans` state currently on `GameState`.

```csharp
public sealed class ChannelTracker
{
    // nick → join time (unix timestamp)
    public void TrackJoin(string nick, long joinTime);
    public void TrackLeave(string nick);
    public void TrackNickChange(string oldNick, string newNick);
    public bool IsOnChannel(string nick);
    public long? GetJoinTime(string nick);

    // Bans auto-set by the bot, removed hourly
    public void AddBan(string mask);
    public List<string> DrainBans();  // returns and clears
}
```

#### `src/Services/NetsplitTracker.cs`

Owns the `Splits` and `PrevOnline` state plus the
`SnapshotOnlinePlayers()` logic.

```csharp
public sealed class NetsplitTracker
{
    // hostmask → (time, account name)
    public void RecordSplit(string hostmask, long time, string account);
    public (long Time, string Account)? TryGetSplit(string hostmask);
    public void RemoveSplit(string hostmask);
    public List<(string Hostmask, string Account)> GetExpiredSplits(long now, int splitWait);

    // Pre-disconnect snapshot for WHO-based auto-login
    public void SnapshotOnlinePlayers(IEnumerable<Player> players);
    public string? TryMatchPrevOnline(string userHost);
    public bool HasPrevOnline { get; }
    public void ClearPrevOnline();

    // Netsplit quit detection
    public static bool IsNetsplitQuit(string message);
}
```

`SnapshotOnlinePlayers` moves here from `GameState`. It iterates the
player collection, records `user@host → name` for online players, and
marks them offline. The method accepts `IEnumerable<Player>` rather than
reaching into `GameState.Players` directly.

`IsNetsplitQuit` moves here from `ChannelEventHandlers`.

### `src/GameState.cs`

Remove:
- `OnChan` dictionary
- `Bans` list
- `Splits` dictionary
- `PrevOnline` dictionary
- `SnapshotOnlinePlayers()` method

### `src/Handlers/ChannelEventHandlers.cs`

- Add `ChannelTracker` and `NetsplitTracker` to constructor.
- `HandleJoin`:
  - Replace `_state.OnChan[nick] = GameState.Now()` with
    `_channelTracker.TrackJoin(nick, now)`.
  - Replace `_state.PrevOnline.Count > 0` check with
    `_netsplitTracker.HasPrevOnline`.
  - Split detection: use `_netsplitTracker.TryGetSplit()` /
    `RemoveSplit()`.
- `HandleQuit`:
  - Replace `_state.OnChan.Remove(nick)` with
    `_channelTracker.TrackLeave(nick)`.
  - Replace `IsNetsplitQuit` call with
    `NetsplitTracker.IsNetsplitQuit()`.
  - Replace `_state.Splits[hostmask] = ...` with
    `_netsplitTracker.RecordSplit(...)`.
- `HandlePart`, `HandleKick`:
  - Replace `_state.OnChan.Remove(nick)` with
    `_channelTracker.TrackLeave(nick)`.
- `HandleNickChange`:
  - Replace `_state.OnChan.Remove` / re-add with
    `_channelTracker.TrackNickChange(old, new)`.
- `CheckSplits`:
  - Replace manual iteration with
    `_netsplitTracker.GetExpiredSplits(now, _config.SplitWait)`.
- `AutoLoginFromWho`:
  - Replace `_state.PrevOnline.TryGetValue` with
    `_netsplitTracker.TryMatchPrevOnline()`.
  - Replace `_state.PrevOnline.Clear()` with
    `_netsplitTracker.ClearPrevOnline()`.
- Remove `IsNetsplitQuit` private method.

### `src/Handlers/MessagePenaltyHandler.cs`

- Add `ChannelTracker` to constructor.
- Replace `_state.OnChan.TryGetValue(nick, out var joinTime)` with
  `_channelTracker.GetJoinTime(nick)`.
- Replace `_state.Bans.Add(banMask)` with
  `_channelTracker.AddBan(banMask)`.

### `src/Handlers/PlayerCommandHandlers.cs`

- Add `ChannelTracker` to constructor.
- Replace `_state.OnChan.ContainsKey(nick)` checks in `HandleRegister`
  and `HandleLogin` with `_channelTracker.IsOnChannel(nick)`.

### `src/Engine/GameClock.cs`

- Add `ChannelTracker` to constructor.
- `PeriodicTasks` — hourly ban removal: replace `_state.Bans` iteration
  with `_channelTracker.DrainBans()`.
- `ProcessLevels` — channel presence check: replace
  `_state.OnChan.ContainsKey(player.Nick)` with
  `_channelTracker.IsOnChannel(player.Nick)`.

### `src/IdleRpgPlugin.cs`

Construct both trackers and pass them to affected classes. Call
`_netsplitTracker.SnapshotOnlinePlayers(_state.Players.Values)` instead
of `_state.SnapshotOnlinePlayers()`.

### Tests

- `tests/Services/ChannelTrackerTests.cs` — join/leave/nick-change
  tracking, ban drain.
- `tests/Services/NetsplitTrackerTests.cs` — split record/retrieve/expire,
  snapshot/match/clear, `IsNetsplitQuit` edge cases.
