# CS-18: REHASH command — live config reload via IOptionsMonitor

**Severity:** Low
**Perl ref:** lines 624-633
**Depends on:** CS-14 (Marv v0.5.0 upgrade)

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

The Perl bot re-reads the config file and applies changes immediately.

## Approach

With `reloadOnChange: true`, editing the JSON config file already triggers
reload automatically. The REHASH command should:

1. Switch from `IOptions<IdleRpgConfig>` to `IOptionsMonitor<IdleRpgConfig>`
   so the plugin always sees current config values.
2. The REHASH command itself becomes a confirmation that config is live — the
   actual reload is automatic. Optionally, REHASH could force a file-touch to
   trigger the reload watcher, but this is likely unnecessary.

## Required changes

### `src/IdleRpgPlugin.cs`

Change the constructor to accept `IOptionsMonitor<IdleRpgConfig>` instead of
`IOptions<IdleRpgConfig>`. Access config via `.CurrentValue` instead of
`.Value`.

### All config consumers

Any class that receives `IdleRpgConfig` directly (injected from
`IOptions<T>.Value` in the plugin constructor) will need to either:
- Receive `IOptionsMonitor<IdleRpgConfig>` and read `.CurrentValue`, or
- Continue receiving the config object but accept that it won't update
  until the next access through the monitor.

Audit all config consumers to determine the best approach. Config values used
in tight loops (e.g., `RpBase` in `GameClock`) should read `.CurrentValue`
lazily rather than caching the config object.

### `src/Handlers/AdminCommandHandlers.cs` — `HandleRehash`

Remove the stub comment. The response message stays the same. Optionally log
a confirmation that the config was reloaded.

### Tests

- Verify that changing config values on the monitor updates the plugin's
  behavior.
- REHASH as admin sends confirmation message.
- REHASH as non-admin sends access denied.
