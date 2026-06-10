# Architecture

This document describes the architecture of the IdleRPG plugin for the Marv IRC bot framework.

## Overview

The plugin is a single Marv plugin (`IdleRpgPlugin`) that implements an IRC idle game. Players register characters and advance by remaining idle in a channel; any activity (talking, nick changes, quitting) incurs time penalties. The game runs random events, combat, quests, and map movement on a 3-second tick loop.

The plugin is structured into four layers:

```
IdleRpgPlugin (entry point, Marv integration)
    │
    ├── Handlers (command and event dispatch)
    │
    ├── Engine (game logic, stateless calculations)
    │
    ├── Models (data structures)
    │
    └── Persistence (TSV file I/O)
```

## Entry Point

**`IdleRpgPlugin`** extends `MarvPlugin` and serves as the composition root. It wires together all engines, handlers, and state in its constructor. It exposes:

- **Command methods** decorated with `[OnCommand]` — one per player/admin command, each delegating to the appropriate handler.
- **Event methods** decorated with `[OnEvent]` — for join, part, quit, nick change, kick, message, and notice events.
- **A tick method** decorated with `[OnInterval(Seconds = 3)]` — the main game loop, delegating to `GameClock.Tick()`.

All commands are DM-only (`DirectOnly = true`) with no prefix, matching the original bot's interface.

## Game State

**`GameState`** is the single mutable state container, analogous to the global `%rps` hash in the original Perl bot. It holds:

| Field | Purpose |
|---|---|
| `Players` | All registered players, keyed by character name |
| `MapItems` | Items on the ground, keyed by `"x:y"` coordinate |
| `Quest` | Current quest state (active quest, questers, waypoints) |
| `OnChan` | Users currently in the game channel, keyed by nick |
| `Splits` | Netsplit tracking for auto-relogin |
| `PrevOnline` | Snapshot of previously online players for WHO-based auto-login |
| `RpReport` / `OldRpReport` | Elapsed-time counters for periodic tasks |

GameState also holds references to stateless engine instances (`LevelCalc`, `PenaltyEngine`, `ItemEngine`, `ModLog`) and a shared `Random` instance.

## Handlers

Handlers translate IRC events and commands into game actions. Each handler class receives `GameState`, `IdleRpgConfig`, `IBot`, and any engines it needs.

### PlayerCommandHandlers

Handles user-facing DM commands: `REGISTER`, `LOGIN`, `LOGOUT`, `WHOAMI`, `NEWPASS`, `ALIGN`, `REMOVEME`, `QUEST`, `STATUS`, `HELP`, `INFO`.

### AdminCommandHandlers

Handles admin DM commands: `DEL`, `DELOLD`, `MKADMIN`, `DELADMIN`, `HOG`, `CHPASS`, `CHUSER`, `CHCLASS`, `PUSH`, `PAUSE`, `SILENT`, `BACKUP`, `RELOADDB`, `DIE`, `RESTART`, `JUMP`, `CLEARQ`, `REHASH`, `IRC`, `TOPIC`, `MOVE`, `PIT`, `FIGHT`, `TELEPORT`. Admin access is checked via `GameState.HasAccess()`.

### ChannelEventHandlers

Handles IRC channel events (join, part, quit, nick change, kick). Applies penalties via `PenaltyEngine`, manages the `OnChan` dictionary, handles netsplit detection/recovery, and removes questers who leave.

### MessagePenaltyHandler

Penalizes online players for speaking in the channel (PRIVMSG or NOTICE). Also enforces advertisement bans for URLs posted within 90 seconds of joining.

## Engine

Engine classes contain the game's core logic. They are constructed once and shared across handlers.

### GameClock

The main tick loop (`rpcheck()` equivalent). On each tick it:
1. Triggers random events (Hand of God, team battles, calamities, godsends, alignment events, war)
2. Moves all online players and checks for collisions
3. Degrades map items over time
4. Checks quest completion or starts new quests
5. Runs periodic tasks (top-player reports, topic updates, backups, ban removal, nick reclaim)
6. Processes level-ups — decrements each online player's TTL, awards levels, triggers item finds and combat challenges
7. Saves the database every 60 seconds

### LevelCalculator

Calculates time-to-level (`ttl()`) and penalty scaling (`penttl()`). Uses exponential growth up to level 60, then switches to linear (1 day per level above 60).

### PenaltyEngine

Calculates and applies time penalties for player actions. Each penalty type has a fixed multiplier (e.g., quit = 20x, part = 200x, kick = 250x) scaled by the penalty TTL for the player's level. Penalties are capped by `LimitPen` configuration.

### ItemEngine

Item-related calculations: computing item sums (with alignment combat modifiers), finding new items on level-up, exchanging items with opponents after combat, and dropping/upgrading items on the map.

### CombatEngine

Handles PvP combat: collision fights (when two players occupy the same map tile), challenge opponents (on level-up or hourly for high-level players), and team battles (random alignment-based team fights).

### EventEngine

Random events that modify player TTL: Hand of God (instant level-up or TTL set to 0), calamity (penalty from event text), godsend (TTL reduction from event text), goodness (good-aligned bonus), evilness (evil-aligned bonus), and war (scaled penalty/bonus based on player count). Also handles item finding on level-up.

### MovementEngine

Moves all online players one step per tick toward a random or quest-directed destination. Detects collisions (two players on the same tile) and triggers fights. Checks for map items at the player's position.

### QuestEngine

Manages the quest lifecycle: starting quests (selecting 4 eligible players), checking timed quest completion, tracking movement quest waypoint arrival, penalizing questers who quit/part, and writing the quest file for external tools.

### DurationFormatter

Formats seconds into the original bot's duration string: `"X day(s), HH:MM:SS"`.

### ModifierLog

Appends timestamped game event messages to the modifier log file (`clog()` equivalent).

## Models

### Player

All persistent state for a registered character: credentials, level, class, TTL, position, alignment, equipment (10 item slots), penalty counters, and online status.

### ItemLevel

A value type representing an item's numeric level and optional unique-item tag character (e.g., `"150d"`). Supports parsing to/from the original string format.

### ItemSlot

Enum of the 10 equipment slots (ring, amulet, charm, weapon, helm, tunic, gloves, shield, leggings, boots) with display-name mappings matching the original bot.

### Alignment

Enum with three values: Neutral, Good, Evil. Good grants +10% combat bonus; Evil incurs -10%.

### Quest

Current quest state: questers (4 player names), type (timed or movement), description text, completion time or waypoint coordinates, and current stage.

### MapItem

An item lying on the map at a specific coordinate: slot type, level, and last-degradation timestamp.

## Persistence

Data is stored in flat TSV files matching the original IdleRPG format for compatibility.

### PlayerDatabase

Loads and saves the player database (`irpg.db`). Each line has 32 tab-separated fields. Comment header line preserved.

### ItemDatabase

Loads and saves the map item database (`items.db`). Each line has 5 tab-separated fields: x, y, type, level, age.

### DatabaseBackup

Copies database files to a `.dbbackup/` directory with Unix timestamp suffixes, triggered every 10 hours.

## Configuration

**`IdleRpgConfig`** holds all tunable parameters (channel name, leveling formula constants, file paths, feature flags, map dimensions, etc.), loaded from the Marv configuration system via `[PluginConfig(Section = "IdleRpg")]` and `IOptionsMonitor<T>`. The `REHASH` admin command reloads config at runtime via `CopyFrom()`.

## Framework Integration

The plugin depends on `Marv.Core` via project reference. Key framework interfaces used:

- **`IBot`** — sending messages, setting modes, changing nicks, setting topics, raw IRC commands
- **`MarvPlugin`** — base class providing lifecycle and DI integration
- **`CommandContext`** — parsed command with sender info, arguments, and reply helpers
- **`[OnCommand]` / `[OnEvent]` / `[OnInterval]`** — declarative handler registration via attributes
- **`IOptionsMonitor<T>`** — configuration binding and hot-reload support

## Lifecycle

Marv tears down and reloads plugins on disconnect. The plugin handles this by:
1. Loading player/item databases from disk on construction
2. Snapshotting online players' `user@host` into `PrevOnline` and clearing their online flags
3. After reconnection, using WHO responses to auto-login players whose `user@host` matches the snapshot

No in-memory state survives across disconnects; the TSV database files are the source of truth.

## Security

- Passwords are hashed using Unix `crypt(3)` via P/Invoke (`DESCrypt`), maintaining compatibility with existing Perl-era password databases
- Admin access is checked per-command via `GameState.HasAccess()`
- The bot owner (configured via `Owner`) cannot be de-admined
