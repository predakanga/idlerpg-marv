# CS-17: INFO command — add uptime, bytes, and queue stats — COMPLETED

**Audit issue:** #9
**Severity:** Low
**Perl ref:** lines 934-955
**Supersedes:** CS-13 (was blocked on Marv stats API)
**Depends on:** CS-14 (Marv v0.5.0 upgrade)
**Status:** Completed

## Problem

The Perl admin INFO response includes uptime, bytes sent/received, and outgoing
queue size. The C# version (CS-13) omitted these because Marv had no stats API.
Marv v0.5.0 provides `IBotStatistics` (via `IBot.Statistics`) and
`IBot.OutboundQueueCount`.

## Perl admin INFO output

```
<count> IRPG users online of <total> total users. <regs> accounts
created since startup. PAUSE_MODE is <0|1>, SILENT_MODE is <0-3>.
Admins online: <list>. Outgoing queue: <n>. Bytes sent/received:
<sent>/<recv>. Uptime: <duration>.
```

## Required changes

### `src/Handlers/PlayerCommandHandlers.cs` — `HandleInfo`

Add `IBotStatistics` (or access via `IBot.Statistics`) to the handler. In the
admin branch (line 441), append the missing fields to the response string:

```csharp
var stats = _bot.Statistics;
var queueSize = _bot.OutboundQueueCount;
var uptime = DurationFormatter.Format((long)stats.Uptime.TotalSeconds);

await Privmsg(nick,
    $"{onlineCount} IRPG users online of {totalCount} total users. " +
    $"{_state.Registrations} accounts created since startup. " +
    $"PAUSE_MODE is {(_state.PauseMode ? 1 : 0)}, " +
    $"SILENT_MODE is {_state.SilentMode}. " +
    $"Admins online: {admins}. " +
    $"Outgoing queue: {queueSize}. " +
    $"Bytes sent/received: {stats.BytesSent}/{stats.BytesReceived}. " +
    $"Uptime: {uptime}.", ct);
```

### CS-13 update

Mark CS-13 as superseded by this spec.

### Tests

- Admin INFO includes uptime, bytes, and queue size from mock statistics.
- Non-admin INFO is unchanged.
