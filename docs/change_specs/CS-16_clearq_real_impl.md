# CS-16: CLEARQ command — use real queue API — COMPLETED

**Severity:** Medium
**Perl ref:** lines 753-757
**Depends on:** CS-14 (Marv v0.5.0 upgrade)
**Status:** Completed

## Problem

The CLEARQ admin command is currently a no-op stub that prints "queue cleared"
without actually clearing anything (see comment at
`src/Handlers/AdminCommandHandlers.cs:455`). Marv v0.5.0 exposes
`IBot.ClearOutboundQueueAsync()` and `IBot.OutboundQueueCount`.

## Perl behavior

```perl
sub clearq {
    undef(@queue);
    chanmsg("Outgoing message queue cleared by $arg[0][0].");
    privmsg("Outgoing message queue cleared.",$arg[0][0]);
}
```

## Required changes

### `src/Handlers/AdminCommandHandlers.cs` — `HandleClearq`

Replace the no-op stub (lines 455-458) with:

```csharp
await _bot.ClearOutboundQueueAsync(ct);
await ChanMsg($"Outgoing message queue cleared by {ctx.Sender.Hostmask}.", ct);
await Privmsg(nick, "Outgoing message queue cleared.", ct);
```

Remove the comment about Marv managing its own queue.

### Tests

- Call CLEARQ as admin — verify `ClearOutboundQueueAsync` is invoked on the
  mock bot and both messages are sent.
- Call CLEARQ as non-admin — verify access denied message.
