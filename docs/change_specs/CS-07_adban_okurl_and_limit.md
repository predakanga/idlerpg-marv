# CS-07: Ad ban must check OkUrl whitelist and enforce ban limit

**Audit issue:** #12
**Severity:** Medium
**Perl ref:** lines 1110-1122

## Problem

The Perl ad ban:
1. Checks URLs against `@{$opts{okurl}}` — whitelisted URLs are not banned.
2. Limits total bans to 12 — after that, no more bans are added.
3. Only checks `http:` (not `https:` or `www.`).

The C# `MessagePenaltyHandler`:
1. Does not check `OkUrl` (config property exists but is unused).
2. Has no ban count limit.
3. Also matches `https:` and `www.` — a broader check.

## Required changes

### `src/Handlers/MessagePenaltyHandler.cs`

1. In `HandleChannelMessage`, before banning, check if the URL matches any
   entry in `_config.OkUrl`. If the message text contains any OkUrl string,
   skip the ban.
2. Add a ban count check: if `_state.Bans.Count >= 12`, skip banning.
3. Narrow `ContainsUrl` to only check `http:` to match Perl behavior, OR
   document the `https:`/`www.` expansion as an intentional improvement.

### Tests

- URL matching an OkUrl entry: no ban.
- Ban count at 12: no further bans added.
- URL not matching OkUrl and ban count < 12: ban applied.
