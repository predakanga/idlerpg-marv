# CS-06: WHO-based auto-login on reconnect

**Audit issues:** #2, #4
**Severity:** Medium
**Perl ref:** lines 380-411 (315 end-of-WHO), 415-425 (352 WHO reply)

## Problem

After connecting, the Perl bot sends `WHO #channel`, parses each 352 reply to
match `user@host` against `%prev_online`, auto-logs matched users back in,
reports a count to the channel, and bulk-voices them. The C# port has no
equivalent — after a reconnect, previously online players must manually log
back in.

## Perl behavior

1. On connect (001), after JOIN, the bot sends `WHO #channel`.
2. Each 352 (WHO reply) contains `nick user host`. The bot builds
   `%prev_online` before disconnect (keyed by `user@host` → username).
3. On 315 (end of WHO), for each matched entry: set the player online,
   update their nick, send a login message, and batch voice changes.
4. Report count: "X users automatically logged in."

## Required changes

### Pre-disconnect snapshot

Before disconnect (or on any quit/error), save a mapping of
`userhost → username` for all currently online players. Store this in
`GameState` (e.g., `Dictionary<string, string> PrevOnline`).

### WHO request

After joining the channel (on 001 or equivalent Marv event), send
`WHO #channel`.

### WHO reply handling

Register a handler for numeric 352 (RPL_WHOREPLY). Parse out `nick`,
`user`, `host`. Check if `user@host` exists in `PrevOnline`. If so,
mark that player as online and record their new nick.

### End-of-WHO handling

Register a handler for numeric 315 (RPL_ENDOFWHO). Batch-voice all
auto-logged-in players. Send a channel message with the count.
Clear `PrevOnline`.

### Framework dependency

This requires handling raw IRC numerics (352, 315). Check whether Marv
exposes these — if not, log in `docs/marv-api-gaps.md`.

### Tests

- Players in `PrevOnline` are auto-logged in when their WHO reply matches.
- Players not in `PrevOnline` are ignored.
- Voice is applied in batches of `ModesPerLine`.
- Count message is sent after end-of-WHO.
