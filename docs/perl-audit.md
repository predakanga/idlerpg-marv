# Perl-to-C# Port Audit

**Date:** 2026-06-09

Line-by-line comparison of `bot.pl` (2697 lines) from
<https://github.com/falsovsky/idlerpg> against the C# implementation in
`src/`.

---

## Infrastructure (lines 1-275) — IRC socket, parse loop, config

These are all pure IRC infrastructure handled by the Marv framework: socket
connection, `CONNECT` loop, `NICK`/`USER` registration, message parsing,
reconnect logic, daemonization, PID file, the main `select()` loop,
`readconfig()`, command-line argument parsing, initial database creation
prompt, `sts()` (send-to-server), `fq()` (message queue flushing).

**Status: Correctly excluded** — Marv handles all of this.

---

## `parse()` — IRC message dispatch (lines 277-1125)

| Perl line(s) | Feature | C# location | Status |
|---|---|---|---|
| 286 | PING/PONG | Marv framework | OK |
| 287-295 | ERROR handling, auto-login on disconnect | Marv framework | OK |
| 297-300 | 433 (nick in use) handling | Marv framework | OK |
| 301-331 | JOIN: onchan, split rejoin, auto-login, bot self-join | `ChannelEventHandlers.HandleJoin` | **Issue 1** |
| 332-346 | QUIT: netsplit detection, penalty | `ChannelEventHandlers.HandleQuit` | OK |
| 347-358 | NICK change: penalty, onchan update | `ChannelEventHandlers.HandleNickChange` | OK |
| 360-363 | PART: penalty | `ChannelEventHandlers.HandlePart` | OK |
| 364-368 | KICK: penalty | `ChannelEventHandlers.HandleKick` | OK |
| 370-372 | NOTICE penalty (to channel, not bot) | `MessagePenaltyHandler.HandleChannelNotice` | OK |
| 373-379 | 001: IDENTIFY, usermode, JOIN | Marv framework | OK |
| 380-411 | 315 (WHO end): auto-login report, voice batch | — | **Issue 2** |
| 412-414 | 005: MODES= extraction | `IdleRpgConfig.ModesPerLine` | **Issue 3** |
| 415-425 | 352 (WHO reply): prev_online matching | — | **Issue 4** |
| 426-430 | CTCP VERSION reply | — | **Issue 5** |
| 434-544 | REGISTER command | `PlayerCommandHandlers.HandleRegister` | **Issue 6** |
| 547-563 | DELOLD command | `AdminCommandHandlers.HandleDelold` | OK |
| 564-578 | DEL command | `AdminCommandHandlers.HandleDel` | OK |
| 579-613 | MKADMIN / DELADMIN | `AdminCommandHandlers.HandleMkadmin/Deladmin` | OK |
| 615-623 | HOG command | `AdminCommandHandlers.HandleHog` | **Issue 7** |
| 624-633 | REHASH command | `AdminCommandHandlers.HandleRehash` | OK (stub) |
| 634-648 | CHPASS command | `AdminCommandHandlers.HandleChpass` | OK |
| 649-668 | CHUSER command | `AdminCommandHandlers.HandleChuser` | OK |
| 669-684 | CHCLASS command | `AdminCommandHandlers.HandleChclass` | OK |
| 686-712 | PUSH command | `AdminCommandHandlers.HandlePush` | OK |
| 713-720 | LOGOUT command | `PlayerCommandHandlers.HandleLogout` | **Issue 8** |
| 721-739 | QUEST query | `PlayerCommandHandlers.HandleQuest` | OK |
| 741-764 | STATUS command | `PlayerCommandHandlers.HandleStatus` | OK |
| 766-776 | WHOAMI command | `PlayerCommandHandlers.HandleWhoami` | OK |
| 777-788 | NEWPASS command | `PlayerCommandHandlers.HandleNewpass` | OK |
| 789-803 | ALIGN command | `PlayerCommandHandlers.HandleAlign` | OK |
| 805-815 | REMOVEME command | `PlayerCommandHandlers.HandleRemoveme` | OK |
| 816-826 | HELP command | `PlayerCommandHandlers.HandleHelp` | OK |
| 827-836 | DIE command | `AdminCommandHandlers.HandleDie` | OK |
| 837-849 | RELOADDB command | `AdminCommandHandlers.HandleReloaddb` | OK |
| 851-859 | BACKUP command | `AdminCommandHandlers.HandleBackup` | OK |
| 861-869 | PAUSE command | `AdminCommandHandlers.HandlePause` | OK |
| 870-881 | SILENT command | `AdminCommandHandlers.HandleSilent` | OK |
| 882-897 | JUMP command | `AdminCommandHandlers.HandleJump` | OK |
| 898-908 | RESTART command | `AdminCommandHandlers.HandleRestart` | OK |
| 909-918 | CLEARQ command | `AdminCommandHandlers.HandleClearq` | OK |
| 919-957 | INFO command | `PlayerCommandHandlers.HandleInfo` | **Issue 9** |
| 959-996 | LOGIN command | `PlayerCommandHandlers.HandleLogin` | OK |
| 1002-1008 | TELEPORT stub | `AdminCommandHandlers.HandleTeleport` | OK |
| 1014-1022 | FIGHT stub | `AdminCommandHandlers.HandleFight` | OK |
| 1028-1035 | IRC raw command | `AdminCommandHandlers.HandleIrc` | OK |
| 1041-1056 | TOPIC command | `AdminCommandHandlers.HandleTopic` | OK |
| 1062-1078 | MOVE command | `AdminCommandHandlers.HandleMove` | **Issue 10** |
| 1084-1099 | PIT command | `AdminCommandHandlers.HandlePit` | **Issue 11** |
| 1105-1123 | Channel PRIVMSG penalty + ad ban | `MessagePenaltyHandler` | **Issue 12** |

---

## Game engine functions

| Perl function | Lines | C# location | Status |
|---|---|---|---|
| `ttl()` | 1181-1186 | `LevelCalculator.Ttl` | OK |
| `penttl()` | 1188-1193 | `LevelCalculator.PenaltyTtl` | OK |
| `duration()` | 1195-1199 | `DurationFormatter.Format` | OK |
| `ts()` | 1202-1206 | Not needed (logging) | OK |
| `hog()` | 1208-1228 | `EventEngine.Hog` | OK |
| `rpcheck()` | 1230-1357 | `GameClock.Tick` | **Issue 13** |
| `war()` | 1359-1432 | `EventEngine.War` | OK |
| `challenge_opp()` | 1434-1491 | `CombatEngine.ChallengeOpp` | OK |
| `team_battle()` | 1493-1548 | `CombatEngine.TeamBattle` | OK |
| `itemlevel()` | 1550-1554 | `ItemLevel.Level` property | OK |
| `itemtag()` | 1556-1560 | `ItemLevel.Tag` property | OK |
| `process_items()` | 1562-1577 | `GameClock.ProcessItems` | **Issue 14** |
| `drop_item()` | 1579-1588 | `EventEngine.DropItem` | OK |
| `downgrade_item()` | 1590-1598 | `ItemEngine.DowngradeItem` | OK |
| `exchange_item()` | 1600-1664 | `EventEngine.ExchangeItem` | OK |
| `find_item()` | 1666-1743 | `EventEngine.FindItem` | OK |
| `loaddb()` | 1746-1823 | `PlayerDatabase.Load` + `ItemDatabase.Load` | **Issue 15** |
| `moveplayers()` | 1826-1974 | `MovementEngine.MovePlayers` | **Issue 16** |
| `mksalt()` | 1977-1979 | `PlayerCommandHandlers.GenerateSalt` | OK |
| `chanmsg()` | 1981-1985 | Various `ChanMsg` methods | OK |
| `privmsg()` | 1987-1998 | Framework handles splitting | OK |
| `notice()` | 2001-2013 | Framework handles splitting | OK |
| `help()` | 2015-2045 | Not needed (CLI) | OK |
| `itemsum()` | 2047-2068 | `ItemEngine.ItemSum` + `BotItemSum` | OK |
| `daemonize()` | 2070-2093 | Not needed (Marv framework) | OK |
| `calamity()` | 2095-2153 | `EventEngine.Calamity` | OK |
| `godsend()` | 2155-2213 | `EventEngine.Godsend` | OK |
| `quest()` | 2217-2261 | `QuestEngine.TryStartQuest` | OK |
| `questpencheck()` | 2263-2283 | `QuestEngine.QuestPenCheck` | OK |
| `clog()` | 2285-2295 | — | **Issue 18** |
| `backup()` | 2297-2307 | `DatabaseBackup.Backup` | OK |
| `penalize()` | 2309-2377 | `PenaltyEngine` + `ChannelEventHandlers` | **Issue 19** |
| `debug()` | 2379-2392 | `ILogger` (framework) | OK |
| `finduser()` | 2394-2402 | `GameState.FindUser` | OK |
| `ha()` | 2404-2411 | `GameState.HasAccess` | OK |
| `checksplits()` | 2413-2421 | `ChannelEventHandlers.CheckSplits` | OK |
| `collision_fight()` | 2423-2472 | `CombatEngine.CollisionFight` | OK |
| `writequestfile()` | 2474-2508 | `QuestEngine.WriteQuestFile` | OK |
| `goodness()` | 2510-2526 | `EventEngine.Goodness` | OK |
| `evilness()` | 2528-2566 | `EventEngine.Evilness` | OK |
| `writedb()` | 2568-2665 | `PlayerDatabase.Save` + `ItemDatabase.Save` | OK |
| `readconfig()` | 2667-2696 | `IdleRpgConfig` (Marv IOptions) | OK |

---

## Issues

### Issue 1 — Auto-login on JOIN: minor behavioral difference

**Perl (lines 304-317):** Netsplit rejoin simply removes the split entry; it
does NOT send a login message or set Online/Nick/LastLogin. The C# version
(ChannelEventHandlers.cs:53-62) additionally sets `Online`, `Nick`,
`LastLogin` and voices. This is actually **more correct** behavior.

**Severity: Low (acceptable difference)**

### Issue 2 — WHO-based auto-login on reconnect: not implemented

**Perl (lines 380-411):** After connecting, the bot sends `WHO #channel`,
matches users against `%prev_online`, auto-logs them in, reports a count, and
bulk-voices them.

The C# port has no equivalent of the WHO-based reconnect flow. This means
after the bot reconnects, previously online players must manually log back in.
The `AutoLogin` config option handles JOIN-based auto-login but not the
WHO-based reconnect flow.

**Severity: Medium**

### Issue 3 — Dynamic MODES= extraction from 005

**Perl (line 413):** Parses `MODES=X` from RPL_ISUPPORT (005) to know how
many mode changes to send per line. The C# port uses a static `ModesPerLine`
config value.

**Severity: Low**

### Issue 4 — WHO reply (352) processing: not implemented

**Perl (lines 415-425):** Individual WHO reply lines are parsed to match users
for auto-login. Missing for same reason as Issue 2.

**Severity: Medium (same as Issue 2)**

### Issue 5 — CTCP VERSION reply: not implemented

**Perl (lines 430-432):** Bot responds to `\1VERSION\1` with version info.

**Severity: Low**

### Issue 6 — REGISTER: phonehome not implemented

**Perl (lines 533-543):** The `phonehome` option sends a registration count to
`jotun.ultrazone.org`. The C# port does not implement this.

**Severity: None (correctly excluded — this was telemetry for the original author)**

### Issue 7 — HOG command doesn't actually call Hog() ⚠️

**Perl (lines 620-622):** After sending the channel message, `hog()` is
called. The C# `AdminCommandHandlers.HandleHog` (line 174) has a comment
"hog() will be called by the event engine (Step 7)" but **never actually
calls it**.

**Severity: HIGH — the admin HOG command announces but does nothing**

**Fix:** Call `EventEngine.Hog()` from `HandleHog`.

### Issue 8 — LOGOUT doesn't trigger quest penalty check ⚠️

**Perl (line 715):** `penalize($username,"logout")` is called, and inside
`penalize()` (line 2315), `questpencheck()` is always called first. The C#
`HandleLogout` calls `ApplyPenalty` directly, but `PenaltyEngine.ApplyPenalty`
does NOT call `QuestPenCheck`. Meanwhile `ChannelEventHandlers` for
quit/part/nick/kick DO call `QuestPenCheck`.

**Severity: HIGH — if a quester uses LOGOUT, the quest penalty for all
players is not applied**

**Fix:** Call `QuestEngine.QuestPenCheck()` in `HandleLogout` before
`ApplyPenalty`.

### Issue 9 — INFO command: missing some fields

**Perl (lines 934-955):** Admin INFO shows bytes sent/received, uptime, queue
size. The C# version omits bytes sent/received, uptime (duration since start),
and queue info.

**Severity: Low (bytes/queue are Marv-internal; uptime is cosmetic)**

### Issue 10 — MOVE command: missing old position in message

**Perl (line 1075):** Response includes
"Moved X from old_x,old_y to new_x,new_y". C# (line 528) says
"X moved to [x,y]" without old position.

**Severity: Low (output mismatch)**

### Issue 11 — PIT command is a stub ⚠️

**Perl (line 1095):** Calls `collision_fight($arg[4], $arg[5])`. C# (line 562)
says "PIT command acknowledged (combat engine pending)" — the combat is
never executed.

**Severity: HIGH — the PIT admin command doesn't actually make the players
fight**

**Fix:** Call `CombatEngine.CollisionFight()` from `HandlePit`.

### Issue 12 — Ad ban: missing okurl check and ban limit

**Perl (lines 1110-1122):** The ad ban checks against `@{$opts{okurl}}`
whitelist, limits to 12 bans. C# `MessagePenaltyHandler` doesn't check
`OkUrl` and has no ban count limit. Also, the Perl only checks `http:` while
the C# also checks `https:` and `www.` — a behavior difference.

**Severity: Medium**

### Issue 13 — Item pickup from map: not implemented ⚠️

**Perl (lines 1960-1973):** Inside `moveplayers()`, after all movement steps,
players pick up items from the ground at their position. If an item on the
ground has a higher level than the player's equipped item of that type,
`exchange_item()` is called and the item is removed from the map.

The C# `MovementEngine.MovePlayers` does NOT include item pickup logic.

**Severity: HIGH — items are dropped on the map (by DropItem) but can never
be picked up by walking over them**

**Fix:** Add item pickup logic at the end of each movement iteration in
`MovementEngine`, matching the Perl logic.

### Issue 14 — process_items: rpitembase config missing

**Perl (line 1568):** Uses `$opts{rpitembase}` to scale item degradation TTL.
The C# `IdleRpgConfig` has no `RpItemBase` config option —
`GameClock.ProcessItems` (line 226) uses `_config.RpBase` instead.

**Severity: Medium — item degradation rate may differ from original**

**Fix:** Add `RpItemBase` property to `IdleRpgConfig`.

### Issue 15 — loaddb: online=0 on initial load not enforced ⚠️

**Perl (line 1797):** On initial load (not RELOADDB), forces `online=0` for
all players: `($sock?$i[8]:0)`. The C# `PlayerDatabase.Load` loads the
`Online` field as-is.

This means if the DB was saved with players online and the bot restarts,
they'll appear online without actually being connected.

**Severity: HIGH — players can be stuck as "online" ghosts after a restart**

**Fix:** Clear all players' `Online` flag after initial load in
`IdleRpgPlugin` constructor.

### Issue 16 — moveplayers: item pickup missing

Same as Issue 13.

### Issue 17 — Quest event selection algorithm

**Perl (lines 2228-2243):** Quest selection uses reservoir sampling across ALL
lines starting with `Q`. The C# pre-loads all quest texts, then uses
`Rng.Next(count)`. Both give equal weight to each quest line.

**Severity: None (equivalent)**

### Issue 18 — Modifier log (clog) not written

**Perl (lines 2285-2295):** `clog()` appends event messages to a modifier log
file. Many events call `clog()` to wrap their channel messages. The C# port
does not write to `modsFile`.

**Severity: Medium — the modifier log file is missing. The config has
`ModsFile` but nothing writes to it.**

### Issue 19 — Penalty notice text differs

**Perl (lines 2336-2343):** For privmsg/notice penalties, the notice says
"for privmsg." or "for notice." The C# `MessagePenaltyHandler` (line 62)
says "for talking in the channel." regardless of type.

**Severity: Low (output mismatch)**

---

## Summary

### HIGH (5 issues — game logic bugs):

1. **HOG command doesn't call Hog()** — announces but does nothing
2. **LOGOUT doesn't trigger quest penalty check** — questers escape penalty
3. **PIT command is a stub** — doesn't call `collision_fight()`
4. **Item pickup from map not implemented** — items drop but can never be
   picked up
5. **Online flag not cleared on initial load** — ghost players after restart

### MEDIUM (4 issues — behavioral differences):

1. **WHO-based auto-login on reconnect** not implemented (Issues 2+4)
2. **Ad ban okurl whitelist** not checked, no ban limit (Issue 12)
3. **rpitembase** config missing — uses rpBase instead (Issue 14)
4. **Modifier log (clog)** not written (Issue 18)

### LOW (5 issues — cosmetic/minor):

1. CTCP VERSION not implemented (Issue 5)
2. MOVE command message doesn't show old position (Issue 10)
3. Message penalty notice text differs (Issue 19)
4. INFO command missing some stats fields (Issue 9)
5. Dynamic MODES= extraction from 005 (Issue 3)
