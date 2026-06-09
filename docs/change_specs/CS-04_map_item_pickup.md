# CS-04: Players must pick up items from the map when moving

**Audit issues:** #13, #16
**Severity:** HIGH
**Perl ref:** lines 1960-1973 (inside `moveplayers()`)

## Problem

`EventEngine.DropItem` places items on the map (`GameState.MapItems`), but
`MovementEngine.MovePlayers` never checks whether a player has walked over a
dropped item. Items accumulate on the map and degrade but are never picked up.

## Perl behavior

After each movement iteration, for each online player at position `(x, y)`:

1. Look up `MapItems["x:y"]`.
2. For each item at that position, compare `item.Level` against the player's
   equipped item of the same `ItemSlot`.
3. If the ground item's level is higher, call `ExchangeItem` (the player gets
   the better item, and their old item replaces it on the map — or it's
   removed if the old item is level 0).
4. Remove the ground item entry after pickup.

## Required changes

### `src/Engine/MovementEngine.cs`

- After calling `MovePlayer(player)` (and after collision-fight checks), add
  an item-pickup check for the player's current position.
- The pickup logic needs access to `GameState.MapItems` (already available
  via `_state`) and `EventEngine.ExchangeItem` or equivalent item-swap logic.
- For each `MapItem` at the player's `"x:y"` key:
  - Get the player's current item for that slot.
  - If `mapItem.Level.Level > playerItem.Level`, perform the exchange.
  - Remove the map item (or replace it with the player's old item if
    level > 0).
- Apply the same logic in both `MoveAllPlayers` and `MoveWithQuest`.

### Dependency injection

`MovementEngine` currently takes `(GameState, IdleRpgConfig, CombatEngine,
IBot)`. Add `EventEngine` (for `ExchangeItem`) or extract the item-swap
logic into a shared method.

### Tests

- Player walks onto a tile with a higher-level item: item is equipped,
  channel message is sent.
- Player walks onto a tile with a lower-level item: nothing happens.
- Player walks onto a tile with multiple items: only the better ones are
  picked up.
- After pickup, the map item entry is removed (or replaced with old item).
