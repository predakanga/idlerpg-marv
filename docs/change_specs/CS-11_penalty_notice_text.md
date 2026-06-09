# CS-11: Penalty notice should distinguish privmsg vs notice

**Audit issue:** #19
**Severity:** Low
**Perl ref:** lines 2336-2343

## Problem

Perl penalty notices say "for privmsg." or "for notice." depending on the
message type. The C# `MessagePenaltyHandler` (line 62) always says
"for talking in the channel." regardless of type.

## Required changes

### `src/Handlers/MessagePenaltyHandler.cs`

Add a `string penaltyType` parameter to `ApplyMessagePenalty`:

- `HandleChannelMessage` passes `"privmsg"`.
- `HandleChannelNotice` passes `"notice"`.

Update the notice text on line 62:
```csharp
$"Penalty of {DurationFormatter.Format(pen)} added to your timer for {penaltyType}."
```
