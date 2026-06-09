# CS-12: Respond to CTCP VERSION requests

**Audit issue:** #5
**Severity:** Low
**Perl ref:** lines 426-432

## Problem

The Perl bot responds to `\1VERSION\1` CTCP requests with version info.
The C# port does not handle CTCP VERSION at all.

## Required changes

### Handler

Add a CTCP VERSION handler (either in `IdleRpgPlugin` or a new handler)
that responds with a NOTICE containing `\x01VERSION IdleRPG C# port\x01`
(or similar version string).

This depends on Marv exposing CTCP events. If it does not, log in
`docs/marv-api-gaps.md`.
