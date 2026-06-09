# CS-13: INFO command missing admin stats fields

**Audit issue:** #9
**Severity:** Low
**Perl ref:** lines 934-955

## Problem

The Perl admin INFO shows bytes sent/received, uptime (duration since
start), and message queue size. The C# version omits these.

## Required changes

### Uptime

Track bot start time in `GameState` (set in `IdleRpgPlugin` constructor).
Display `DurationFormatter.Format(now - startTime)` in the INFO response.

### Bytes sent/received, queue size

These are Marv-internal and may not be exposed. If the framework provides
them, include them. Otherwise, omit and note in `docs/marv-api-gaps.md`.
