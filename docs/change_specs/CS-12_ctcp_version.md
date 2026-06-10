# CS-12: Respond to CTCP VERSION requests

**Audit issue:** #5
**Severity:** Low
**Perl ref:** lines 426-432
**Status:** Rejected

## Problem

The Perl bot responds to `\1VERSION\1` CTCP requests with version info.
The C# port does not handle CTCP VERSION at all.

## Decision

Rejected in favour of allowing the CTCP VERSION response to be configured
upstream in Marv. The framework should handle VERSION replies with a
configurable version string, rather than individual plugins implementing
their own CTCP handlers.

See `docs/marv-api-gaps.md` for the upstream feature request.
