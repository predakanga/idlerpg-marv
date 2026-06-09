# CS-03: PIT command must call CombatEngine.CollisionFight()

**Audit issue:** #11
**Severity:** HIGH
**Perl ref:** lines 1084-1099

## Problem

`AdminCommandHandlers.HandlePit` (line 532) validates both player names but
then sends a stub message ("PIT command acknowledged (combat engine pending)")
instead of calling `CombatEngine.CollisionFight()`.

## Required changes

### `src/Handlers/AdminCommandHandlers.cs`

- `AdminCommandHandlers` must receive or resolve a `CombatEngine` instance
  (can share the same constructor change as CS-01 if both are applied).
- Replace the stub message on line 562 with:
  `await _combat.CollisionFight(ctx.Args[0], ctx.Args[1], ct);`
- Remove the "combat engine pending" comment on line 561.

### Dependency injection

Add `CombatEngine` as a constructor parameter to `AdminCommandHandlers`.
Update `IdleRpgPlugin.cs` to pass `combatEngine`.

### Tests

- Verify that `HandlePit` triggers `CollisionFight` with the correct
  player names.
- Verify that validation still rejects unknown usernames before fighting.
