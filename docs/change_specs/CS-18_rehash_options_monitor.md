# CS-18: REHASH command — explicit config reload via IOptionsMonitor — COMPLETED

**Severity:** Low
**Perl ref:** lines 624-633
**Depends on:** CS-14 (Marv v0.5.0 upgrade)
**Status:** Completed

## Problem

The REHASH admin command is a stub that prints "Reread config file" without
actually reloading anything (see `src/Handlers/AdminCommandHandlers.cs:619`).
Marv v0.5.0 enables `reloadOnChange: true` on file-based config providers,
so `IOptionsMonitor<T>.OnChange` fires when the config file is edited.

## Perl behavior

```perl
sub rehash {
    readconfig();
    privmsg("Reread config file.",$arg[0][0]);
}
```

The Perl bot re-reads the config file only when an admin explicitly issues
REHASH — config changes on disk have no effect until then.

## Approach

To match Perl's explicit-reload semantics, the plugin should **not** switch to
reading `IOptionsMonitor<T>.CurrentValue` live. Instead:

1. Accept `IOptionsMonitor<IdleRpgConfig>` in the constructor.
2. Snapshot `.CurrentValue` into the existing `IdleRpgConfig` field at startup
   (same behavior as today's `IOptions<T>.Value`).
3. On REHASH, copy `.CurrentValue` over the stored config snapshot so
   subsequent code sees the updated values.

This keeps config stable between REHASH calls, matching the original behavior
where editing the config file does nothing until the admin explicitly reloads.

## Required changes

### `src/IdleRpgPlugin.cs`

Change the constructor parameter from `IOptions<IdleRpgConfig>` to
`IOptionsMonitor<IdleRpgConfig>`. Store both the monitor and a mutable config
field:

```csharp
private readonly IOptionsMonitor<IdleRpgConfig> _configMonitor;
private IdleRpgConfig _config;

// In constructor:
_configMonitor = configMonitor;
_config = configMonitor.CurrentValue;
```

All existing code that reads `_config` continues to work unchanged — it sees
the startup snapshot until REHASH is called.

### `src/Handlers/AdminCommandHandlers.cs` — `HandleRehash`

Replace the stub with a call back to the plugin (or a delegate/action) that
copies the latest config:

```csharp
_config = _configMonitor.CurrentValue;
```

The response message stays the same: `"Reread config file."`.

### All config consumers

No changes needed. Handler classes and engines already receive
`IdleRpgConfig` by reference from the plugin. As long as the plugin's
`_config` field is the single source of truth passed to all consumers, the
REHASH update propagates naturally. Audit to confirm no consumer caches a
private copy of individual config values at construction time.

### Tests

- Config changes on the monitor are **not** visible until REHASH is called.
- After REHASH, the updated config values are visible to engines/handlers.
- REHASH as admin sends confirmation message.
- REHASH as non-admin sends access denied.
