# CS-28: Deduplicate `MovementEngine`

**Severity:** Low
**Category:** Refactoring — DRY
**Dependencies:** CS-26 (CombatResolver — for cleaner combat calls)

## Problem

`MovementEngine` (216 lines) has two methods — `MoveAllPlayers` (lines
65–91) and `MoveWithQuest` (lines 93–173) — that duplicate the core
movement/collision/pickup loop. The non-quest portion of `MoveWithQuest`
(lines 132–155) is nearly identical to `MoveAllPlayers`. Any bug fix or
behavior change to the movement loop must be applied in two places.

## Required changes

### `src/Engine/MovementEngine.cs`

#### Extract shared loop

Create a private method that handles the common movement, collision, and
pickup logic for a set of players:

```csharp
private async Task MoveAndProcess(
    IEnumerable<(string Name, Player Player)> players,
    Dictionary<string, (string User, bool Battled)> positions,
    int onlineCount,
    CancellationToken ct)
```

This method contains the body currently duplicated between
`MoveAllPlayers` lines 67–91 and `MoveWithQuest` lines 132–155:
1. Call `MovePlayer(player)`.
2. Check for collision at new position.
3. Trigger `CheckAdminBow` and `CollisionFight` if applicable.
4. Call `PickUpItems`.

#### Simplify `MoveAllPlayers`

Becomes a one-liner delegating to `MoveAndProcess` with all online
players.

#### Simplify `MoveWithQuest`

1. Check quest waypoint arrival (existing logic, unchanged).
2. Call `MoveAndProcess` for non-questers.
3. Move questers toward target (existing quest-specific movement,
   unchanged).
4. Call `PickUpItems` for questers.

#### Extract static `Step` method

The `MovePlayer` method mutates the player's X/Y directly. Extract a
pure static method for testability:

```csharp
internal static (int X, int Y) Step(
    int x, int y, int mapX, int mapY, Random rng)
```

Returns the new position after one random step with wrapping. `MovePlayer`
becomes:

```csharp
private void MovePlayer(Player player)
{
    (player.X, player.Y) = Step(
        player.X, player.Y, _config.MapX, _config.MapY, _state.Rng);
}
```

### Tests

- `tests/Engine/MovementEngineTests.cs`:
  - `Step` wraps correctly at map boundaries (X > MapX → 0, X < 0 → MapX,
    same for Y).
  - `Step` moves by at most 1 in each axis.
  - Collision fight triggers when two players occupy the same tile
    (existing test, verify still passes).
  - Item pickup occurs after movement (existing test, verify still passes).
  - Quest movement: non-questers move normally while questers move toward
    target.

**Net effect:** ~30 lines removed, one potential source of divergence
eliminated.
