# CS-01: HOG command must call EventEngine.Hog()

**Audit issue:** #7
**Severity:** HIGH
**Perl ref:** lines 620-622

## Problem

`AdminCommandHandlers.HandleHog` (line 162) sends the channel announcement but
never calls `EventEngine.Hog()`. The comment on line 174 says "hog() will be
called by the event engine (Step 7)" but nothing triggers it.

## Required changes

### `src/Handlers/AdminCommandHandlers.cs`

- `HandleHog` must receive or resolve an `EventEngine` instance.
- After the `ChanMsg` call, invoke `await eventEngine.Hog(ct)`.
- Remove the misleading comment on line 174.

### Dependency injection

`AdminCommandHandlers` currently takes `(GameState, IdleRpgConfig, IBot)`.
Add `EventEngine` as a fourth constructor parameter and store it.
Update `IdleRpgPlugin.cs` (line 53) to pass `eventEngine` when constructing
`AdminCommandHandlers`.

### Rename

`Hog` is shorthand for "Hand of God" — rename `EventEngine.Hog()` to
`EventEngine.HandOfGod()` and `HandleHog` to `HandleHandOfGod` (or similar)
for clarity. Update all call sites and the command registration.

### Tests

- Verify that calling the HOG command results in `EventEngine.HandOfGod()`
  being invoked.
