# CS-10: MOVE command should show old position in response

**Audit issue:** #10
**Severity:** Low
**Perl ref:** line 1075

## Problem

Perl MOVE response: `"Moved X from old_x,old_y to new_x,new_y"`.
C# response (line 528): `"X moved to [x,y]."` — missing old position.

## Required changes

### `src/Handlers/AdminCommandHandlers.cs`

In `HandleMove` (line 501), capture the player's old position before
overwriting:

```csharp
var oldX = player.X;
var oldY = player.Y;
player.X = x;
player.Y = y;
await Privmsg(nick, $"{ctx.Args[0]} moved from [{oldX},{oldY}] to [{x},{y}].", ct);
```
