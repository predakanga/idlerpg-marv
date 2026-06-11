# Refactoring Change Specs

Ordered sequence of change specs to refactor from the current architecture to
the idealized architecture. Each spec is designed to be independently
committable with all tests passing after completion.

---

## CS-R01: Extract `IGameClock`

**Goal:** Replace the static `GameState.Now()` with an injectable time
provider so that time-dependent logic can be tested deterministically.

**Files to create:**
- `src/Services/IGameClock.cs` — interface with a single `long Now()` method.
- `src/Services/SystemGameClock.cs` — production implementation wrapping
  `DateTimeOffset.UtcNow.ToUnixTimeSeconds()`.

**Files to modify:**
- `GameState.cs` — remove the static `Now()` method. Add an `IGameClock`
  property (set via constructor or required init). Replace all internal
  `GameState.Now()` calls with the instance method.
- Every file that currently calls `GameState.Now()`:
  - `IdleRpgPlugin.cs` (constructor — passes clock to GameState)
  - `Engine/GameClock.cs` (level processing, periodic tasks)
  - `Engine/EventEngine.cs` (item drops, DropItem)
  - `Engine/QuestEngine.cs` (quest start/completion/penalty)
  - `Handlers/ChannelEventHandlers.cs` (join time, split tracking, auto-login)
  - `Handlers/MessagePenaltyHandler.cs` (advert ban timing)
  - `Handlers/AdminCommandHandlers.cs` (backup timestamp, delold cutoff)
  - `Persistence/ItemDatabase.cs` (age conversion on load)

**Approach:** `GameState` keeps a `Clock` property that all callers use
instead of the static method. This is a minimal-disruption change — callers
switch from `GameState.Now()` to `_state.Clock.Now()` (or receive the clock
directly). The static method is removed entirely.

**Test changes:** Add a `TestGameClock` to the test project that returns a
controllable timestamp. Update existing tests to use it where they currently
rely on real time.

---

## CS-R02: Extract `IChannelMessenger`

**Goal:** Eliminate the `ChanMsg()` / `LoggedChanMsg()` / `Notice()` /
`Privmsg()` helper methods duplicated across 8 classes.

**Files to create:**
- `src/Services/IChannelMessenger.cs` — interface:
  ```
  SendToChannel(text, ct)
  SendToUser(nick, text, ct)
  NoticeUser(nick, text, ct)
  LogAndSendToChannel(text, ct)
  ```
- `src/Services/ChannelMessenger.cs` — implementation taking `IBot`,
  `IdleRpgConfig`, and a `Func<int>` (or reference) for silent mode. Owns
  the `ModifierLog` instance for `LogAndSendToChannel`.

**Files to modify (remove private helper methods, inject messenger):**
- `Engine/CombatEngine.cs` — remove `ChanMsg()`, `LoggedChanMsg()`
- `Engine/EventEngine.cs` — remove `ChanMsg()`, `LoggedChanMsg()`, `Notice()`
- `Engine/MovementEngine.cs` — remove `ChanMsg()`, `LoggedChanMsg()`
- `Engine/QuestEngine.cs` — remove `ChanMsg()`, `LoggedChanMsg()`
- `Engine/GameClock.cs` — remove `ChanMsg()`
- `Handlers/PlayerCommandHandlers.cs` — remove `ChanMsg()`, `Privmsg()`, `Notice()`
- `Handlers/AdminCommandHandlers.cs` — remove `ChanMsg()`, `Privmsg()`
- `Handlers/ChannelEventHandlers.cs` — remove `ChanMsg()`

Each class adds `IChannelMessenger` to its constructor and replaces
`ChanMsg(x, ct)` → `_messenger.SendToChannel(x, ct)`, etc.

**Design note:** `ModifierLog` becomes an implementation detail of
`ChannelMessenger.LogAndSendToChannel()` rather than living on `GameState`.

---

## CS-R03: Extract `PasswordService`

**Goal:** Move password hashing out of `PlayerCommandHandlers` into a
dedicated service.

**Files to create:**
- `src/Security/PasswordService.cs` — contains `Hash()`, `Verify()`,
  `GenerateSalt()`, and the `UnixCrypt()` compatibility shim. No interface
  needed (single implementation, no reason to swap).

**Files to modify:**
- `Handlers/PlayerCommandHandlers.cs` — remove `HashPassword()`,
  `VerifyPassword()`, `GenerateSalt()`, `UnixCrypt()`. Accept
  `PasswordService` in constructor. Update `HandleRegister` (hash),
  `HandleLogin` (verify), `HandleNewpass` (hash).
- `Handlers/AdminCommandHandlers.cs` — currently calls
  `PlayerCommandHandlers.HashPassword()` from `HandleChpass`. Accept
  `PasswordService` in constructor instead.
- `DESCrypt.cs` — no changes, remains as the P/Invoke wrapper consumed by
  `PasswordService`.

**Size:** ~80 lines moved, no logic changes.

---

## CS-R04: Extract `ChannelTracker` and `NetsplitTracker`

**Goal:** Pull channel-presence tracking and netsplit tracking out of
`GameState` and `ChannelEventHandlers` into focused service classes.

**Files to create:**
- `src/Services/ChannelTracker.cs` — owns the `OnChan` dictionary and
  the `Bans` list. Methods: `TrackJoin(nick)`, `TrackLeave(nick)`,
  `TrackNickChange(old, new)`, `IsOnChannel(nick)`, `GetJoinTime(nick)`,
  `AddBan(mask)`, `DrainBans() → List<string>`.
- `src/Services/NetsplitTracker.cs` — owns the `Splits` and `PrevOnline`
  dictionaries plus the `SnapshotOnlinePlayers()` logic currently on
  `GameState`. Methods: `RecordSplit(hostmask, account)`,
  `TryGetSplit(hostmask) → (account)?`, `RemoveSplit(hostmask)`,
  `GetExpiredSplits(now, splitWait) → List`,
  `SnapshotOnlinePlayers(players)`,
  `TryMatchPrevOnline(userHost) → charName?`, `ClearPrevOnline()`.

**Files to modify:**
- `GameState.cs` — remove `OnChan`, `Bans`, `Splits`, `PrevOnline`,
  and `SnapshotOnlinePlayers()`.
- `Handlers/ChannelEventHandlers.cs` — use `ChannelTracker` and
  `NetsplitTracker` instead of `_state.OnChan`, `_state.Splits`,
  `_state.PrevOnline`. Extract `CheckSplits()` body to use
  `NetsplitTracker.GetExpiredSplits()`.
- `Handlers/MessagePenaltyHandler.cs` — use `ChannelTracker.GetJoinTime()`
  for advert-ban timing, `ChannelTracker.AddBan()` for ban tracking.
- `Handlers/PlayerCommandHandlers.cs` — use `ChannelTracker.IsOnChannel()`
  for the "you're not in the channel" checks in `HandleRegister` and
  `HandleLogin`.
- `Engine/GameClock.cs` — use `ChannelTracker.DrainBans()` for hourly ban
  removal. Use `ChannelTracker.IsOnChannel()` for the level-progression
  channel-presence check.
- `IdleRpgPlugin.cs` — construct and pass the new services.

---

## CS-R05: Extract `PlayerRepository`

**Goal:** Replace direct `_state.Players` dictionary access with a
repository that provides indexed lookups and encapsulates the player
collection.

**Files to create:**
- `src/Services/PlayerRepository.cs` — concrete class (no interface yet —
  add one later if test-swapping is needed). Wraps `Dictionary<string, Player>`
  plus a secondary `Dictionary<string, string>` for nick → character name
  lookups (maintained on login/logout/nick-change). Key methods:
  - `FindByNick(nick) → Player?` (O(1) via index, replacing the linear scan
    in `GameState.FindUser()`)
  - `FindByName(name) → Player?`
  - `TryGet(name, out Player) → bool`
  - `Exists(name) → bool`
  - `IsAdmin(name?) → bool`
  - `Add(player)` / `Remove(name)`
  - `OnlinePlayers → IEnumerable<Player>`
  - `AllPlayers → IReadOnlyDictionary<string, Player>`
  - `SetOnline(name, nick, userHost)` / `SetOffline(name)` (maintain nick index)
  - `Count` / `OnlineCount`
  - `ReplaceAll(dict)` (for RELOADDB)

**Files to modify:**
- `GameState.cs` — remove `Players` dictionary, `FindUser()`, `HasAccess()`.
  Add a `PlayerRepository` property.
- All files that access `_state.Players` or `_state.FindUser()` — there are
  many, so this is done in two sub-steps:
  1. First, replace `_state.Players` with `_state.Repo` (or similar) as a
     thin passthrough to keep the diff reviewable.
  2. Then, update each call site to use repository methods instead of raw
     dictionary access.

**Major call sites:**
- `PlayerCommandHandlers` — `FindUser()` in every method, `Players[]`,
  `Players.ContainsKey()`, `Players.Remove()`, `Players[x] = y`
- `AdminCommandHandlers` — same patterns plus `Players.Count`,
  `Players.Where()`
- `ChannelEventHandlers` — `FindUser()`, iteration for auto-login
- `MessagePenaltyHandler` — `FindUser()`
- `Engine/GameClock.cs` — `Players.Values.Count()`, `Players.Values.Where()`,
  iteration for level-ups, `Players.OrderByDescending()` for reports
- `Engine/CombatEngine.cs` — `Players[name]`, `Players.Keys.Where()`,
  `Players.Values.Where()`
- `Engine/EventEngine.cs` — `Players.Values.Where()`, `Players[name]`
- `Engine/MovementEngine.cs` — `Players` iteration
- `Engine/QuestEngine.cs` — `Players.Where()`, `Players.TryGetValue()`
- `Persistence/PlayerDatabase.cs` — Load returns dict, Save takes dict.
  The repository wraps these.

**Nick index maintenance:** `SetOnline` / `SetOffline` / nick-change events
update the secondary index. This replaces the O(n) linear scan in `FindUser()`
with O(1).

---

## CS-R06: Interface-wrap persistence

**Goal:** Wrap `PlayerDatabase` and `ItemDatabase` behind interfaces so
persistence can be swapped in tests.

**Files to create:**
- `src/Persistence/IPlayerStore.cs` — interface with `Load()` and `Save()`.
- `src/Persistence/IItemStore.cs` — interface with `Load()` and `Save()`.
- `src/Persistence/TsvPlayerStore.cs` — wraps existing `PlayerDatabase`
  static methods, holds the file path.
- `src/Persistence/TsvItemStore.cs` — wraps existing `ItemDatabase` static
  methods, holds the file path.

**Files to modify:**
- `PlayerDatabase.cs` / `ItemDatabase.cs` — keep as-is (static utility
  classes), now called by the Tsv wrappers.
- `IdleRpgPlugin.cs` — construct Tsv stores, pass them for loading.
- `Engine/GameClock.cs` — use `IPlayerStore.Save()` instead of calling
  `PlayerDatabase.Save()` directly.
- `Handlers/AdminCommandHandlers.cs` — use stores for `BACKUP`,
  `RELOADDB`, `DIE`, `RESTART`, `JUMP`.

**Size:** Small — new files are thin wrappers, existing static classes
untouched.

---

## CS-R07: Pure-ify calculators

**Goal:** Make `PenaltyEngine` and `ItemEngine` purely computational — no
state mutation.

### PenaltyEngine → PenaltyCalculator

- Rename `PenaltyEngine` to `PenaltyCalculator`.
- Remove `ApplyPenalty()` (which both calculates and mutates the player).
  Keep only `CalculatePenalty()`.
- Each caller that currently calls `ApplyPenalty()` now does:
  ```csharp
  var pen = _penaltyCalc.CalculatePenalty(type, player.Level, msgLen);
  player.Next += pen;
  player.PenXxx += pen;
  // set offline if applicable
  ```
  This makes the mutation explicit at each call site.

**Call sites:**
- `ChannelEventHandlers` — quit, part, nick, kick handlers
- `PlayerCommandHandlers` — logout handler
- `MessagePenaltyHandler` — message penalty

### ItemEngine cleanup

- The current `ItemEngine` has a mix of pure methods (`ItemSum`,
  `BotItemSum`, `DowngradeItem`, `RandomSlot`) and is accessed via
  `_state.ItemEngine`. Move the pure static methods to a static class
  `ItemCalculator`. The instance method `ItemSum` (which needs `_botNick`)
  takes `botNick` as a parameter instead.
- Remove `ItemEngine` from `GameState`.

**Files to modify:**
- `Engine/PenaltyEngine.cs` → rename to `PenaltyCalculator.cs`, remove
  `ApplyPenalty()`.
- `Engine/ItemEngine.cs` → rename to `ItemCalculator.cs`, make all methods
  static (pass `botNick` where needed).
- `GameState.cs` — remove `PenaltyEngine` and `ItemEngine` properties.
- All callers — inject calculators directly instead of via `_state`.

---

## CS-R08: Extract `CombatResult` and refactor `CombatEngine`

**Goal:** Separate combat outcome computation from messaging and state
mutation.

**Files to create:**
- `src/Models/CombatOutcome.cs` — result types:
  ```csharp
  record struct CombatOutcome(
      string Winner, string Loser,
      long WinnerTimeChange, long LoserTimeChange,
      CriticalStrike? Crit, ItemSteal? Steal);
  record struct CriticalStrike(string Target, long Penalty);
  record struct ItemSteal(ItemSlot Slot, ItemLevel WinnerGets, ItemLevel LoserGets);
  record struct TeamBattleOutcome(
      List<string> Winners, List<string> Losers,
      long TimeChange, string Summary);
  ```

**Files to modify:**
- `Engine/CombatEngine.cs` — split each method into two parts:
  1. **Resolve** — pure function returning a result type. Takes item sums,
     RNG, levels. No `IBot`, no `CancellationToken`.
  2. **Apply + announce** — takes the result, mutates players, sends
     messages. This part stays in `CombatEngine` (or moves to callers).

  Concretely:
  - `CollisionFight` → `ResolveCollisionFight(...)` returning
    `CombatOutcome`, plus `ApplyAndAnnounceCollision(outcome, ct)`.
  - `ChallengeOpp` → `ResolveChallengeOpp(...)` + apply/announce.
  - `TeamBattle` → `ResolveTeamBattle(...)` + apply/announce.

**Benefit:** Combat resolution becomes testable by asserting on the returned
`CombatOutcome` without mocking `IBot`. The announce methods are thin
formatters.

---

## CS-R09: Split `EventEngine`

**Goal:** Break the 468-line `EventEngine` into focused parts.

**Files to create:**
- `src/Engine/EventTextLoader.cs` — loads calamity/godsend/quest texts from
  the events file. Currently the `LoadEvents()` and `LoadQuests()` methods
  of `EventEngine` and `QuestEngine` respectively. Combine into one loader
  that returns a typed result:
  ```csharp
  record EventTexts(
      List<string> Calamities,
      List<string> Godsends,
      List<QuestTemplate> Quests);
  ```

**Files to modify:**
- `Engine/EventEngine.cs` — remove `LoadEvents()`, `_calamityTexts`,
  `_godsendTexts`. Receive `EventTexts` (or the lists directly) via
  constructor. Remove `DropItem()`, `ExchangeItem()`, `FindItem()` — these
  are item operations, not "events." Move them to a new `ItemExchanger`
  (see below) or keep them on `EventEngine` but clearly separated if
  the move is too disruptive.
- `Engine/QuestEngine.cs` — remove `LoadQuests()`, `_questTexts`. Receive
  quest templates via constructor.
- `IdleRpgPlugin.cs` — call `EventTextLoader.Load()` once, pass results to
  engines.

**Optional further split:** The individual event methods (`HandOfGod`,
`Calamity`, `Godsend`, `Goodness`, `Evilness`, `War`) could each become
their own class, but this is diminishing returns. Grouping them in
`EventEngine` is fine as long as the text loading and item operations
are extracted.

---

## CS-R10: Deduplicate `MovementEngine`

**Goal:** Eliminate the ~50 lines of duplicated movement/collision/pickup
logic between `MoveAllPlayers` and `MoveWithQuest`.

**Approach:** Extract a shared `MoveAndProcess` method that takes a
filtered player list and a position-tracking dictionary:

```csharp
private async Task MoveAndProcess(
    IEnumerable<(string Name, Player Player)> players,
    Dictionary<string, (string User, bool Battled)> positions,
    int onlineCount,
    Func<Player, (int X, int Y)>? targetOverride,
    CancellationToken ct)
```

Both `MoveAllPlayers` and `MoveWithQuest` call this with different player
sets. The quest path passes the quest target as the movement override for
questers.

**Files to modify:**
- `Engine/MovementEngine.cs` — refactor the two methods to share the
  common loop. Extract `MovePlayer` step logic into a static
  `Step(x, y, mapX, mapY, rng)` returning `(int X, int Y)` for testability.

**Size:** Net reduction of ~30 lines.

---

## CS-R11: Add `QuestState` enum to `Quest` model

**Goal:** Replace the current combination of `IsActive` (derived from
`Questers.Count > 0`) and `Stage` (integer) with an explicit state enum
that prevents invalid states.

**Files to create/modify:**
- `Models/Quest.cs` — add:
  ```csharp
  enum QuestState { Inactive, Stage1, Stage2 }
  ```
  Replace `Stage` (int) and `IsActive` (bool property) with a single
  `State` property. `Clear()` sets `State = Inactive`.

- `Engine/QuestEngine.cs` — update `TryStartQuest`, `CheckTimedQuestCompletion`,
  `QuestPenCheck` to use `quest.State` instead of `quest.IsActive` / `quest.Stage`.
- `Engine/MovementEngine.cs` — update quest-directed movement checks.
- `Engine/GameClock.cs` — update quest tick checks.
- `Handlers/PlayerCommandHandlers.cs` — update `HandleQuest`.
- `Persistence` — if quest state is persisted to the quest file, update
  the write/read to use the enum.

**Size:** Small model change with grep-and-replace at call sites.

---

## CS-R12: Split `PlayerCommandHandlers` into per-command classes

**Goal:** Replace the 501-line monolith with one class per command.

**Files to create:**
```
src/Commands/RegisterCommand.cs
src/Commands/LoginCommand.cs
src/Commands/LogoutCommand.cs
src/Commands/WhoamiCommand.cs
src/Commands/NewpassCommand.cs
src/Commands/AlignCommand.cs
src/Commands/RemovemeCommand.cs
src/Commands/QuestCommand.cs
src/Commands/StatusCommand.cs
src/Commands/HelpCommand.cs
src/Commands/InfoCommand.cs
```

Each class receives only what it needs via constructor (e.g.,
`RegisterCommand` needs `PlayerRepository`, `PasswordService`,
`IChannelMessenger`, `IdleRpgConfig`). Each has a single public
`Execute(CommandContext, CancellationToken)` method.

**Files to modify:**
- `Handlers/PlayerCommandHandlers.cs` — delete after extraction.
- Move `HasControlCodes` / `HasNonPrintable` to a small static
  `InputValidation` utility class in `src/Services/`.

**Files to delete:**
- `Handlers/PlayerCommandHandlers.cs`

---

## CS-R13: Split `AdminCommandHandlers` into per-command classes

**Goal:** Same as CS-R12 but for the 622-line admin handler.

**Files to create:**
```
src/Commands/Admin/DelCommand.cs
src/Commands/Admin/DeloldCommand.cs
src/Commands/Admin/MkadminCommand.cs
src/Commands/Admin/DeladminCommand.cs
src/Commands/Admin/HogCommand.cs
src/Commands/Admin/ChpassCommand.cs
src/Commands/Admin/ChuserCommand.cs
src/Commands/Admin/ChclassCommand.cs
src/Commands/Admin/PushCommand.cs
src/Commands/Admin/PauseCommand.cs
src/Commands/Admin/SilentCommand.cs
src/Commands/Admin/BackupCommand.cs
src/Commands/Admin/ReloaddbCommand.cs
src/Commands/Admin/DieCommand.cs
src/Commands/Admin/RestartCommand.cs
src/Commands/Admin/JumpCommand.cs
src/Commands/Admin/ClearqCommand.cs
src/Commands/Admin/RehashCommand.cs
src/Commands/Admin/IrcCommand.cs
src/Commands/Admin/TopicCommand.cs
src/Commands/Admin/MoveCommand.cs
src/Commands/Admin/PitCommand.cs
src/Commands/Admin/FightCommand.cs
src/Commands/Admin/TeleportCommand.cs
```

**Pattern:** Each admin command class follows the same shape:
1. Check admin access via `PlayerRepository.IsAdmin()`.
2. Validate args.
3. Execute.

Extract a small base class or helper for the repeated admin-access check
if desired, but a shared one-liner is fine too.

**Files to delete:**
- `Handlers/AdminCommandHandlers.cs`

---

## CS-R14: Split `ChannelEventHandlers` into per-event classes

**Goal:** Break the 276-line file into focused event handlers.

**Files to create:**
```
src/Events/JoinHandler.cs
src/Events/QuitHandler.cs
src/Events/PartHandler.cs
src/Events/KickHandler.cs
src/Events/NickChangeHandler.cs
```

The `AutoLoginFromWho` method moves to `JoinHandler` (it's only called
from `HandleJoin` when the bot itself joins).

`IsNetsplitQuit` moves to `NetsplitTracker` (from CS-R04).

**Files to delete:**
- `Handlers/ChannelEventHandlers.cs`

---

## CS-R15: Simplify `IdleRpgPlugin` with a command registry

**Goal:** Replace the ~260 lines of one-liner delegate methods with a
registry-based dispatch.

**Approach:** Create a `CommandRegistry` that maps command names to command
instances. The plugin registers all commands in its constructor, then has
a single `[OnCommand]` handler (or a small set grouped by attribute
requirements) that looks up and dispatches.

However, if Marv's `[OnCommand]` attribute system requires individual
methods for each command name, use a different approach: a static
`CommandRouter` class that holds a `Dictionary<string, Func<CommandContext,
CancellationToken, Task>>` populated in the constructor. The plugin still
needs one `[OnCommand]` per command name (Marv constraint), but each is a
trivially generated one-liner delegating to the router.

If the boilerplate truly can't be eliminated due to Marv's attribute model,
this spec can be deprioritized or skipped — the per-command split (CS-R12,
CS-R13) already delivers the main readability win.

**Files to modify:**
- `IdleRpgPlugin.cs` — constructor builds all command instances and the
  router. The 40+ `[OnCommand]` methods become thin one-liners delegating to
  `_router.Execute("commandname", ctx, ct)`, or remain as-is if the
  attribute constraint makes the router pointless.

---

## CS-R16: Dissolve `GameState`

**Goal:** Final cleanup — remove `GameState` as a class now that its
contents have been distributed.

**Preconditions:** CS-R01 through CS-R07 must be complete. After those
specs, `GameState` should be reduced to holding only:
- `Quest` — owned by `QuestManager` after CS-R09
- `PauseMode` / `SilentMode` — move to `IdleRpgConfig` as mutable
  runtime-config properties
- `LastReg` / `Registrations` — move to `RegisterCommand` as local state
- `RpReport` / `OldRpReport` / `LastTime` — move to `GameClock`/`GameTick`
  as internal bookkeeping
- `PrimNick` — pass from config or `IBot.Self.Nick`
- `Rng` — inject `Random` directly where needed

Once all fields are relocated, `GameState.cs` is deleted.

**Files to modify:**
- Every file that still references `GameState` — by this point, most
  references should already be gone. The remaining ones are wired through
  the constructor in `IdleRpgPlugin.cs`.
- `IdleRpgPlugin.cs` — no longer creates a `GameState`. Instead constructs
  the individual services and passes them to engines/commands/handlers.

**Files to delete:**
- `GameState.cs`

---

## Execution Order and Dependencies

```
CS-R01 (IGameClock)          ──┐
CS-R02 (IChannelMessenger)   ──┤
CS-R03 (PasswordService)     ──┤── independent, can be done in any order
CS-R04 (Channel/Netsplit)    ──┤
CS-R06 (Persistence ifaces)  ──┘
         │
CS-R05 (PlayerRepository)   ←── benefits from R04 being done (fewer
         │                       GameState fields to work around)
CS-R07 (Pure calculators)    ←── no hard dependency, but cleaner after R05
         │
CS-R08 (CombatResult)       ←── depends on R07 (uses ItemCalculator)
CS-R09 (Split EventEngine)  ←── depends on R02 (uses IChannelMessenger)
CS-R10 (Dedup Movement)     ←── depends on R08 (uses CombatResolver)
CS-R11 (QuestState enum)    ←── independent, small
         │
CS-R12 (Split Player cmds)  ←── depends on R02, R03, R05
CS-R13 (Split Admin cmds)   ←── depends on R02, R03, R05, R06
CS-R14 (Split Event hdlrs)  ←── depends on R04
         │
CS-R15 (Plugin registry)    ←── depends on R12, R13, R14
CS-R16 (Dissolve GameState) ←── depends on all above
```

Specs R01–R04 and R06 form a foundation layer with no interdependencies.
After those, R05 and R07 unlock the engine refactors (R08–R10). The
command/handler splits (R12–R14) depend on the services being in place.
R15 and R16 are cleanup that come last.
