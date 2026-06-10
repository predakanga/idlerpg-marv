# CS-15: Configure CTCP VERSION response via Marv — COMPLETED

**Audit issue:** #5
**Severity:** Low
**Perl ref:** lines 426-430
**Supersedes:** CS-12 (rejected — awaited upstream support)
**Depends on:** CS-14 (Marv v0.5.0 upgrade)
**Status:** Completed

## Problem

The Perl bot responds to CTCP VERSION with its version string. CS-12 was
rejected in favour of upstream support. Marv v0.5.0 now provides
`CtcpVersionResponse` in `MarvConfiguration` to customize or suppress the
VERSION reply — no plugin code needed.

## Required changes

### Documentation / configuration example

Document the recommended `CtcpVersionResponse` value in the plugin's config
example or README so operators know to set it:

```json
{
  "CtcpVersionResponse": "IdleRPG v3.3 (C# port)"
}
```

This is a Marv-level config property, not a plugin config property. No C# code
changes are needed — Marv handles the CTCP reply automatically.

### CS-12 update

Update CS-12 to reference that the upstream feature now exists in v0.5.0 and
point to this spec.

### `docs/marv-api-gaps.md`

Remove or mark the "Configurable CTCP VERSION response" entry as resolved.

### Tests

No plugin tests needed — this is Marv framework behavior. Verify by CTCP
VERSION query in an integration environment.
