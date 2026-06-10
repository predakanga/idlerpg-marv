# CS-06: Auto-login on reconnect — COMPLETED

**Audit issues:** #2, #4
**Severity:** Medium
**Perl ref:** lines 380-411 (315 end-of-WHO), 415-425 (352 WHO reply)
**Status:** Completed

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

## Approach options

The best approach depends on IRC server capabilities:

1. **`userhost-in-names` capability** (preferred): If the server advertises
   this IRCv3 capability, NAMES replies (353) include `user@host` alongside
   each nick. Since the bot receives NAMES automatically on JOIN, no extra
   command is needed — just parse the extended NAMES response and match
   against `PrevOnline`.

2. **`labeled-response` capability**: If available, `SendAndAwaitAsync` can
   send `WHO #channel` and cleanly collect the response. This is the most
   reliable fallback.

3. **WHO without labeled-response**: The bot sends `WHO #channel` and
   collects 352 replies until 315 (end of WHO). Without labeled-response,
   replies must be correlated by channel name, which is fragile if multiple
   WHO requests overlap.

The implementation should prefer (1) > (2) > (3), falling back as needed.
This requires `SendAndAwaitAsync` to handle the fallback case gracefully
when `labeled-response` is not available — see `docs/marv-api-gaps.md`.

## Required changes

### Pre-disconnect snapshot

Before disconnect (or on any quit/error), save a mapping of
`userhost → username` for all currently online players. Store this in
`GameState` (e.g., `Dictionary<string, string> PrevOnline`).

### Post-join matching

After joining the channel, obtain the list of `nick + user@host` for
channel members (via whichever mechanism is available) and match against
`PrevOnline`. For each match: set the player online, update their nick,
and queue a voice change.

### Completion

After matching is complete, batch-voice all auto-logged-in players and
send a channel message with the count. Clear `PrevOnline`.

### Tests

- Players in `PrevOnline` are auto-logged in when their user@host matches.
- Players not in `PrevOnline` are ignored.
- Voice is applied in batches of `ModesPerLine`.
- Count message is sent after matching completes.
