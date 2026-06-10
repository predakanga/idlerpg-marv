# CS-14: Upgrade Marv submodule to v0.5.0 — COMPLETED

**Severity:** Medium
**Perl ref:** N/A (infrastructure)
**Status:** Completed

## Problem

The Marv submodule is pinned to v0.4.0. Version 0.5.0 adds APIs that unblock
several deferred change specs (CS-06, CS-13) and enable proper implementations
where we currently have stubs (CLEARQ, REHASH, CTCP VERSION).

## Required changes

### `lib/marv` submodule

Update the submodule reference from v0.4.0 to v0.5.0:

```bash
cd lib/marv && git checkout v0.5.0
cd ../.. && git add lib/marv
```

### Build verification

Run `dotnet build` to confirm no breaking changes affect the plugin. The v0.5.0
release is additive (new interfaces and properties) so no source changes are
expected for compilation.

### `docs/marv-api-gaps.md`

Mark the following gaps as resolved by v0.5.0:

- **No bot uptime or traffic statistics** — resolved by `IBotStatistics`
  (`IBot.Statistics`)
- **No outgoing message queue access** — resolved by
  `IBot.OutboundQueueCount` and `ClearOutboundQueueAsync`
- **Configurable CTCP VERSION response** — resolved by
  `CtcpVersionResponse` config property
- **`SendAndAwaitAsync` should fall back** — resolved by ENDOF* fallback
- **No config hot-reload mechanism** — resolved by `reloadOnChange: true`
  enabling `IOptionsMonitor<T>.OnChange`

### Tests

- Existing test suite passes without modification.
