# Perl-to-C# Port Audit (2026-06-12)

Line-by-line audit of `bot.pl` from [falsovsky/idlerpg](https://github.com/falsovsky/idlerpg)
against the C# implementation in `src/`.

---

## Table of Contents

- [Methodology](#methodology)
- [Summary](#summary)
- [Missing Features](#missing-features)
- [Behavioral Discrepancies](#behavioral-discrepancies)
- [Integer-Division Bugs in Perl (Fixed in C#)](#integer-division-bugs-in-perl-fixed-in-c)
- [Intentional Improvements](#intentional-improvements)
- [Section-by-Section Findings](#section-by-section-findings)
  - [Initialization & Config (lines 1–276)](#initialization--config-lines-1276)
  - [Parse / Commands (lines 277–1126)](#parse--commands-lines-2771126)
  - [Engine Core (lines 1127–1435)](#engine-core-lines-11271435)
  - [Items & Combat (lines 1434–1826)](#items--combat-lines-14341826)
  - [Movement, Events & Persistence (lines 1826–2696)](#movement-events--persistence-lines-18262696)

---

## Methodology

The original `bot.pl` (2696 lines) was split into five sections and each was
audited independently against the C# codebase. IRC connection mechanics
(socket I/O, PING/PONG, raw protocol) are handled by the Marv framework and
were excluded.

## Summary

The port is **substantially complete**. All core game formulas, commands,
events, persistence formats, and data models are correctly implemented.
The main findings are:

- **4 missing IRC/infrastructure features** (all IRC services integration)
- **3 already-resolved features** (via Marv v0.5.0 upgrade, CS-15/16/17)
- **10 behavioral discrepancies** (mostly minor output format differences)
- **5 Perl integer-division bugs** that the C# port fixes (intentionally or not)
- **4 intentional improvements** over the original

---

## Missing Features

| # | Feature | Perl Location | Severity | Notes |
|---|---------|--------------|----------|-------|
| 1 | `botident` (NickServ IDENTIFY on connect) | line 376 | Medium | No way to identify the bot to IRC services. |
| 2 | `botmodes` (user modes after connect, e.g. `+i`) | line 376 | Low | No user-mode setting on 001. |
| 3 | `botopcmd` (raw IRC command on channel join) | line 309–310 | Medium | No ChanServ OP or equivalent. |
| 4 | `botghostcmd` (NickServ GHOST before nick reclaim) | line 1320 | Medium | C# only does `ChangeNickAsync`; cannot recover nick from NickServ. |

Items 1–4 could be addressed with a single "IRC services integration" config
block.

### Already Resolved

| Feature | Resolution |
|---------|------------|
| CTCP VERSION response (line 430–433) | Marv v0.5.0 `CtcpVersionResponse` config property (CS-15). |
| Byte counters (`$outbytes`/`$inbytes`) | Marv v0.5.0 `IBotStatistics.BytesSent`/`BytesReceived`, used in `InfoCommand.cs` (CS-17). |
| Message queue (`@queue`/`$freemessages`) | Marv v0.5.0 `IBot.OutboundQueueCount` + `ClearOutboundQueueAsync`, used in `InfoCommand.cs` and `ClearqCommand.cs` (CS-16/CS-17). |

### Intentionally Omitted

| Feature | Reason |
|---------|--------|
| `phonehome` (HTTP telemetry to `jotun.ultrazone.org`) | Third-party telemetry, not game logic. |
| First-run interactive admin wizard (lines 146–191) | Not suitable for a framework plugin. Operators use REGISTER + MKADMIN. |
| `daemonize()` | Framework/OS concern. |

---

## Behavioral Discrepancies

| # | Location | Perl Behavior | C# Behavior | Severity |
|---|----------|--------------|-------------|----------|
| 1 | WHO end (315) message | `"N users matching M hosts automatically logged in; accounts: A, B, C"` | `"N users automatically logged in."` | Low |
| 2 | 005 MODES= parsing | Dynamically updates `modesperline` from server | Static config value only | Low |
| 3 | INFO (non-admin) | Includes `"On via server: ..."` | Server name omitted | Low |
| 4 | INFO (admin) | `sprintf "%.2fkb sent, %.2fkb received"` + queue stats | Different format, less detail, no byte/queue stats | Low |
| 5 | Ad-ban URL detection | Checks `http:` only | Also checks `https://` and `www.` (broader) | Low |
| 6 | IRC raw command | Full remaining args sent as-is | Parsed into command + single trailing param — multi-param raw commands may break | Medium |
| 7 | Ban removal | Up to 4 per MODE (`-bbbb`) | One MODE per ban | Low (Marv API gap) |
| 8 | `prev_online` key format | `nick!user@host` (exact match) | `user@host` (nick-agnostic, more permissive) | Low |
| 9 | Netsplit quit penalty timing | Applied immediately at quit time | Deferred until split expiry in `CheckSplits()` | Low |
| 10 | Nick change userhost update | Regex replaces only nick before `!` | `string.Replace(oldNick, newNick)` — could replace in user/host portion | Low |

---

## Integer-Division Bugs in Perl (Fixed in C#)

A recurring pattern in the Perl code: `int($gain/100)` where `$gain` is 5–12
performs **integer division**, yielding 0. This means the timer change is
always zero — the bot prints messages about time gained/lost but nothing
actually changes. The C# port uses `/ 100.0` (floating-point), which correctly
applies the percentage.

All five locations share this pattern:

| Location | Perl Sub | C# Method | Effect in Perl |
|----------|----------|-----------|----------------|
| Calamity time penalty | `calamity` (line 2095) | `EventEngine.Calamity()` | Timer never changed |
| Godsend time acceleration | `godsend` (line 2155) | `EventEngine.Godsend()` | Timer never changed |
| Goodness time reduction | `goodness` (line 2510) | `EventEngine.Goodness()` | Timer never changed |
| Evilness time penalty | `evilness` (line 2528) | `EventEngine.Evilness()` | Timer never changed |
| Collision fight gain/loss | `collision_fight` (line 2423) | `CombatEngine.ResolveCollisionFight()` | Timer never changed |

**Decision needed:** If the goal is exact behavioral parity with the original,
these should use integer division (making them no-ops). If the goal is "what
the original *intended*," the C# floating-point version is correct.

---

## Intentional Improvements

| # | Location | Improvement |
|---|----------|-------------|
| 1 | `process_items` iteration | Perl iterates forward while splicing (skips items after removal). C# iterates backward — correct. |
| 2 | `process_items` TTL guard | C# adds `if (ttl <= 0) ttl = 1` to prevent infinite stall. |
| 3 | MOVE coord validation | Perl uses `&&` (rejects only if *both* coords invalid — a bug). C# correctly rejects if *either* is invalid. |
| 4 | `rand(0)` edge case | C# clamps `NextInt64(Math.Max(1, sum))` to avoid exceptions for zero-item-sum players. |

---

## Section-by-Section Findings

### Initialization & Config (lines 1–276)

#### Configuration Options (lines 42–103)

All game-relevant config options are ported to `IdleRpgConfig.cs`:

| Status | Options |
|--------|---------|
| **Present** | `botchan`, `helpurl`, `admincommurl`, `doban`, `silentmode`, `writequestfile`, `questfilename`, `voiceonlogin`, `noccodes`, `nononp`, `mapurl`, `statuscmd`, `self_clock`, `modsfile`, `casematters`, `detectsplits`, `autologin`, `splitwait`, `allowuserinfo`, `noscale`, `owner`, `owneraddonly`, `ownerdelonly`, `senduserlist`, `limitpen`, `mapx`, `mapy`, `modesperline`, `okurl`, `eventsfile`, `rpstep`, `rpbase`, `rppenstep`, `itemdbfile`, `dbfile` |
| **Missing (IRC infra)** | `botident`, `botmodes`, `botopcmd`, `botghostcmd` |
| **N/A (framework)** | `server`, `ipv6`, `botuser`, `botrlnm`, `localaddr`, `reconnect`, `reconnect_wait`, `pidfile`, `verbose`, `debug`, `debugfile` |

#### Runtime State Variables (lines 109–142)

All game-state variables have C# equivalents:

| Perl | C# |
|------|-----|
| `%rps` | `PlayerRepository` + `Player` model |
| `%quest` | `Quest` model |
| `%mapitems` | `MapItemManager` |
| `%onchan` | `ChannelTracker._onChan` |
| `%split` | `NetsplitTracker._splits` |
| `%prev_online` | `NetsplitTracker._prevOnline` |
| `$rpreport` / `$oldrpreport` | `GameClock._rpReport` / `_oldRpReport` |
| `$lastreg` / `$registrations` | `RegisterCommand._lastReg` / `.Registrations` |
| `$lasttime` | `GameClock._lastTime` |
| `$pausemode` / `$silentmode` | `IdleRpgConfig.PauseMode` / `.SilentMode` |
| `@bans` | `ChannelTracker._bans` |

Resolved via Marv v0.5.0: `$outbytes`/`$inbytes` → `IBotStatistics.BytesSent`/`BytesReceived`,
`@queue`/`$freemessages` → `IBot.OutboundQueueCount` + `ClearOutboundQueueAsync`.

#### Main Loop (lines 235–274)

The game tick gate (`self_clock` interval check) maps to `[OnInterval]` on
`OnGameTick` in `IdleRpgPlugin.cs`. SIGHUP config reload maps to the REHASH
command + `IOptionsMonitor` hot-reload.

---

### Parse / Commands (lines 277–1126)

#### Player Commands — All Present

| Command | C# File | Status |
|---------|---------|--------|
| REGISTER | `RegisterCommand.cs` | Correct |
| LOGIN | `LoginCommand.cs` | Correct (uses `NoticeUser`) |
| LOGOUT | `LogoutCommand.cs` | Correct |
| NEWPASS | `NewpassCommand.cs` | Correct |
| ALIGN | `AlignCommand.cs` | Correct (verify `ToDisplayName()` returns lowercase) |
| REMOVEME | `RemovemeCommand.cs` | Correct |
| HELP | `HelpCommand.cs` | Correct |
| WHOAMI | `WhoamiCommand.cs` | Correct |
| STATUS | `StatusCommand.cs` | Correct |
| INFO | `InfoCommand.cs` | Format differs (see discrepancies table) |
| QUEST | `QuestCommand.cs` | Correct |

#### Admin Commands — All Present

| Command | C# File | Status |
|---------|---------|--------|
| DIE | `DieCommand.cs` | No "no-reconnect" flag (framework concern) |
| RELOADDB | `ReloaddbCommand.cs` | Correct |
| BACKUP | `BackupCommand.cs` | Correct |
| PAUSE | `PauseCommand.cs` | Correct |
| SILENT | `SilentCommand.cs` | Correct |
| REHASH | `RehashCommand.cs` | Correct |
| CHPASS | `ChpassCommand.cs` | Correct |
| CHUSER | `ChuserCommand.cs` | Correct |
| CHCLASS | `ChclassCommand.cs` | Correct |
| PUSH | `PushCommand.cs` | Correct |
| MKADMIN | `MkadminCommand.cs` | Correct |
| DELADMIN | `DeladminCommand.cs` | Correct |
| DEL | `DelCommand.cs` | Correct |
| DELOLD | `DeloldCommand.cs` | Correct |
| RESTART | `RestartCommand.cs` | Just disconnects (needs external process manager) |
| JUMP | `JumpCommand.cs` | Just disconnects (no server-switch support) |
| IRC | `IrcCommand.cs` | Multi-param raw commands may break (see discrepancies) |
| CLEARQ | `ClearqCommand.cs` | Correct |
| TOPIC | `TopicCommand.cs` | Correct |
| MOVE/TP | `MoveCommand.cs` / `TeleportCommand.cs` | Correct (MOVE validation improved) |
| HOG | `HogCommand.cs` | Correct |
| PIT | `PitCommand.cs` | Correct |
| FIGHT | `FightCommand.cs` | Correct (stub) |

#### IRC Event Handlers — All Present

| Event | C# File | Status |
|-------|---------|--------|
| JOIN | `JoinHandler.cs` | Correct (missing `botopcmd`) |
| PART | `PartHandler.cs` | Correct |
| QUIT | `QuitHandler.cs` | Correct |
| KICK | `KickHandler.cs` | Correct |
| NICK | `NickChangeHandler.cs` | Correct (userhost update imprecise — see discrepancies) |
| Channel PRIVMSG | `MessagePenaltyHandler.cs` | Correct (URL detection broader — see discrepancies) |
| Channel NOTICE | `MessagePenaltyHandler.cs` | Correct |

---

### Engine Core (lines 1127–1435)

#### `ttl` / `penttl` → `LevelCalculator`

Exact match. Both level-60 cap formulas and penalty-step variant correct.

#### `duration` → `DurationFormatter.Format()`

Exact match. `"X day(s), HH:MM:SS"` format preserved.

#### `hog` → `EventEngine.HandOfGod()`

Exact match. 4/5 win probability, [5,75]% range, messages correct.

#### `rpcheck` → `GameClock.Tick()` + `PeriodicTasks()`

Order of operations correct. All probability thresholds for random events
match. Level-up logic, quest completion, team battle triggers, movement,
save frequency — all correct.

Minor: ban removal uses one MODE per ban instead of batched `-bbbb`
(Marv API limitation).

#### `war` → `EventEngine.War()`

Exact match. Quadrant classification, roll calculation, winner/loser
determination, TTL halving/doubling, message formatting all correct.

---

### Items & Combat (lines 1434–1826)

#### `challenge_opp` → `CombatEngine.ChallengeOpp()`

Exact match. Level < 25 skip chance, bot opponent probability, gain formulas,
critical strike factors (good=50, evil=20, neutral=35), item steal mechanics
all correct.

#### `team_battle` → `CombatEngine.ResolveTeamBattle()`

Exact match. 6-player minimum, polar coordinate sorting, rotation, 20% gain
multiplier all correct.

#### `itemlevel` / `itemtag` → `ItemLevel` model

Correct. Level/tag parsing matches.

#### `process_items` → `GameClock.ProcessItems()`

Correct with two improvements: backward iteration (fixes Perl splice bug)
and TTL floor of 1 (prevents infinite stall).

#### `drop_item` / `downgrade_item` → `EventEngine` / `ItemCalculator`

Exact match. Downgrade min-level table (no 'c' entry) correctly reproduced.

#### `exchange_item` → `EventEngine.ExchangeItem()`

Exact match. All 8 unique item flavor texts (`a` through `h`) match.

#### `find_item` → `EventEngine.FindItem()`

Exact match. Level generation loop, all unique item branches (level thresholds,
1/40 probability, slot assignments), fallthrough to ordinary item exchange
all correct.

#### `loaddb` → `PlayerDatabase.Load()` + `ItemDatabase.Load()`

Exact match. All 32 player fields in correct order. Item DB 5-field format
with age-to-lasttime conversion correct.

---

### Movement, Events & Persistence (lines 1826–2696)

#### `moveplayers` → `MovementEngine.MovePlayers()`

Correct. Movement formulas, map wrapping, quest type-2 stage transitions,
admin-bow chance, collision fight trigger, directed quester movement all match.

Minor: on the tick a movement quest completes, C# returns early and skips
the item-pickup pass for that tick only.

#### `chanmsg` / `privmsg` / `notice` → `ChannelMessenger`

Correct. Silent-mode bitwise semantics match. Missing: the `$force` parameter
to bypass silent mode (not used in practice for game logic).

#### `itemsum` → `ItemCalculator.ItemSum()`

Correct. Alignment modifiers (evil × 0.9, good × 1.1), truncation, and
bot-opponent max-plus-one all match.

#### `calamity` / `godsend` / `goodness` / `evilness`

All event logic correct **except** the integer-division issue (see
[dedicated section](#integer-division-bugs-in-perl-fixed-in-c) above).
Item effects (10% degradation for calamity, ×1.1 boost for godsend) are
correct.

#### `quest` → `QuestEngine.TryStartQuest()`

Correct. Level > 39 eligibility, 10-hour login requirement, random 4-player
selection, type 1 time window (12–24h), both announcement formats match.

#### `questpencheck` → `QuestEngine.QuestPenCheck()`

Correct. `15 * penttl(level) / rpbase` penalty formula, quest cleared,
12-hour cooldown all match.

#### `penalize` → `PenaltyCalculator` + handler classes

Correct. All multipliers match: quit=20, nick=30, message=length, part=200,
kick=250, logout=20. `limitpen` cap and `rpbase` divisor correct.

#### `collision_fight` → `CombatEngine.ResolveCollisionFight()`

Correct (with integer-division fix noted above). Roll comparison, critical
strike 1/35 chance, item steal 1/25 chance with level-20 requirement all match.

#### `checksplits` → `NetsplitTracker.CheckSplits()`

Correct. Expired entries mark player offline and are removed.

#### `writedb` → `PlayerDatabase.Save()` + `ItemDatabase.Save()`

Correct. 32-column field order matches exactly. Item DB age computation correct.

#### `readconfig` → `IdleRpgConfig` (via `IOptionsMonitor`)

All game-relevant options mapped. Channel-key stripping handled by config
binding.

#### `mksalt` → `PasswordService.GenerateSalt()`

Correct. Same 64-char alphabet, 2-char output.

#### `backup` → `DatabaseBackup.Backup()`

Correct. Both DB files copied to `.dbbackup/` with timestamp suffix.

#### `writequestfile` → `QuestEngine.WriteQuestFile()`

Correct. Both type-1 and type-2 output formats match, including the `S` line
semantics (qtime for type 1, stage for type 2).

---

## Conclusion

The port is faithful to the original. The missing features are all
IRC-infrastructure items that could be added as config options. The behavioral
discrepancies are minor output formatting differences. The most notable
finding is the set of Perl integer-division bugs — a decision should be made
on whether to preserve the original's (broken) behavior or keep the C# fixes.
