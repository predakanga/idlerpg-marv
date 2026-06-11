# CS-26: Extract `CombatResult` and refactor `CombatEngine`

**Severity:** Medium
**Category:** Refactoring — pure logic extraction
**Dependencies:** CS-25 (ItemCalculator — static methods available)

## Problem

`CombatEngine` (219 lines) interleaves three concerns in each method:
1. Combat math (roll dice, compare sums, determine outcome)
2. Player state mutation (adjust TTL, swap items)
3. IRC messaging (format and send results)

This makes combat outcomes impossible to test without mocking `IBot`. The
outcome logic is buried inside message-formatting code.

## Required changes

### New files

#### `src/Models/CombatOutcome.cs`

Value types describing combat results:

```csharp
public readonly record struct CombatOutcome(
    string Winner,
    string Loser,
    long WinnerRoll,
    long LoserRoll,
    int WinnerSum,
    int LoserSum,
    long WinnerTimeChange,
    CriticalStrike? Crit,
    ItemSteal? Steal);

public readonly record struct CriticalStrike(
    string Target,
    long Penalty);

public readonly record struct ItemSteal(
    ItemSlot Slot,
    ItemLevel WinnerGets,
    ItemLevel LoserGets);

public readonly record struct TeamBattleOutcome(
    List<Player> Winners,
    List<Player> Losers,
    long TimeChange,
    long WinnerRoll,
    long LoserRoll,
    int WinnerSum,
    int LoserSum,
    int MapX,
    int MapY);
```

### `src/Engine/CombatEngine.cs`

Split each public method into a resolve step and an apply-and-announce step.

#### `CollisionFight`

Extract `ResolveCollisionFight(Player attacker, Player defender,
string botNick, Random rng) → CombatOutcome` — pure function. No `IBot`,
no `CancellationToken`. Computes rolls, determines winner, decides
critical strike and item steal.

`CollisionFight` becomes:
```csharp
public async Task CollisionFight(string u, string opp, CancellationToken ct)
{
    var outcome = ResolveCollisionFight(playerU, playerOpp, _botNick, _rng);
    ApplyCombatOutcome(outcome, playerU, playerOpp);
    await AnnounceCombatOutcome(outcome, "come upon", ct);
}
```

#### `ChallengeOpp`

Extract `ResolveChallengeOpp(...)` — same pattern. The bot-as-opponent
logic (fake opponent with `BotItemSum`) is part of the resolve step.

#### `TeamBattle`

Extract `ResolveTeamBattle(List<Player> online, int mapX, int mapY,
Random rng) → TeamBattleOutcome?` — pure function. Returns null if
fewer than 6 online players. Selects players, splits teams, computes
rolls.

### Helper methods

#### `ApplyCombatOutcome(outcome, winner, loser)`

Applies TTL changes, critical strike penalty, and item swap to the
player objects. No I/O.

#### `AnnounceCombatOutcome(outcome, verb, ct)`

Formats and sends the channel messages via `IChannelMessenger` (CS-20).
The `verb` parameter distinguishes "come upon" (collision) from
"challenged" (challenge).

### Tests

- `tests/Engine/CombatEngineTests.cs` — test resolve methods with
  controlled `Random` (seeded). Assert on `CombatOutcome` fields:
  - Winner is the player with the higher roll.
  - Time change is correctly calculated from level and gain percentage.
  - Critical strike fires when RNG hits the threshold.
  - Item steal fires when conditions are met (level 20+, opponent item
    is better).
  - Team battle selects 6 nearest players and splits correctly.
- No need to mock `IBot` for resolve tests.
