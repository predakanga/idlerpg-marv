# Change Specifications Index

Derived from [perl-audit.md](../perl-audit.md) — a line-by-line comparison of
`bot.pl` against the C# port.

## HIGH — Game logic bugs

| Spec | Title | Status | Dependencies | Audit issues |
|------|-------|--------|--------------|--------------|
| [CS-01](CS-01_hog_command_call_hog.md) | HOG command must call `Hog()` | Not started | None | #7 |
| [CS-02](CS-02_logout_quest_penalty.md) | LOGOUT must trigger quest penalty check | Not started | None | #8 |
| [CS-03](CS-03_pit_command_collision_fight.md) | PIT command must call `CollisionFight()` | Not started | None | #11 |
| [CS-04](CS-04_map_item_pickup.md) | Players must pick up items from the map | Not started | None | #13, #16 |
| [CS-05](CS-05_clear_online_on_load.md) | Clear Online flags on initial load | Not started | None | #15 |

## MEDIUM — Behavioral differences

| Spec | Title | Status | Dependencies | Audit issues |
|------|-------|--------|--------------|--------------|
| [CS-06](CS-06_who_based_autologin.md) | WHO-based auto-login on reconnect | Not started | Marv raw-numeric support (352, 315) | #2, #4 |
| [CS-07](CS-07_adban_okurl_and_limit.md) | Ad ban OkUrl whitelist and ban limit | Not started | None | #12 |
| [CS-08](CS-08_rpitembase_config.md) | Add `RpItemBase` config for item degradation | Not started | None | #14 |
| [CS-09](CS-09_modifier_log.md) | Implement modifier log (`clog`) writing | Not started | None | #18 |

## LOW — Cosmetic / minor

| Spec | Title | Status | Dependencies | Audit issues |
|------|-------|--------|--------------|--------------|
| [CS-10](CS-10_move_old_position.md) | MOVE command show old position | Not started | None | #10 |
| [CS-11](CS-11_penalty_notice_text.md) | Penalty notice distinguish privmsg vs notice | Not started | None | #19 |
| [CS-12](CS-12_ctcp_version.md) | Respond to CTCP VERSION | Not started | Marv CTCP event support | #5 |
| [CS-13](CS-13_info_missing_fields.md) | INFO command missing admin stats | Not started | Marv stats API (bytes, queue) | #9 |

## Dependency notes

- **CS-01 and CS-03** both add constructor parameters to `AdminCommandHandlers`.
  Implement together or sequentially to avoid merge conflicts.
- **CS-02** adds a constructor parameter to `PlayerCommandHandlers`.
- **CS-06** requires Marv to expose raw IRC numerics (352, 315). If unavailable,
  this must be logged in `docs/marv-api-gaps.md` and deferred.
- **CS-12** requires Marv to expose CTCP events. Same caveat as CS-06.
- **CS-13** partially depends on Marv exposing internal stats (bytes sent/received,
  queue size). Uptime can be implemented independently.

## Suggested implementation order

1. **CS-05** — one-line fix, highest impact (ghost players after restart)
2. **CS-01 + CS-03** — batch the `AdminCommandHandlers` DI changes together
3. **CS-02** — standalone `PlayerCommandHandlers` DI change
4. **CS-08** — trivial config addition
5. **CS-10, CS-11** — small output fixes
6. **CS-07** — ad ban logic, self-contained
7. **CS-04** — largest change, new logic in `MovementEngine`
8. **CS-09** — new class + wiring across multiple engines
9. **CS-06, CS-12, CS-13** — framework-dependent, may need upstream work
