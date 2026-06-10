# Change Specifications Index

Derived from [perl-audit.md](../perl-audit.md) — a line-by-line comparison of
`bot.pl` against the C# port.

| Spec | Title | Severity | Status | Dependencies | Audit issues |
|------|-------|----------|--------|--------------|--------------|
| [CS-01](CS-01_hog_command_call_hog.md) | HOG command must call `HandOfGod()` | HIGH | Done | None | #7 |
| [CS-02](CS-02_logout_quest_penalty.md) | LOGOUT must trigger quest penalty check | HIGH | Done | None | #8 |
| [CS-03](CS-03_pit_command_collision_fight.md) | PIT command must call `CollisionFight()` | HIGH | Done | None | #11 |
| [CS-04](CS-04_map_item_pickup.md) | Players must pick up items from the map | HIGH | Done | None | #13, #16 |
| [CS-05](CS-05_clear_online_on_load.md) | Clear Online flags on initial load | HIGH | Not started | None | #15 |
| [CS-06](CS-06_who_based_autologin.md) | Auto-login on reconnect | Medium | Not started | CS-14 (Marv v0.5.0 — SendAndAwaitAsync fallback now available) | #2, #4 |
| [CS-07](CS-07_adban_okurl_and_limit.md) | Ad ban OkUrl whitelist | Medium | Done | None | #12 |
| [CS-08](CS-08_rpitembase_config.md) | Add `RpItemBase` config for item degradation | Medium | Done | None | #14 |
| [CS-09](CS-09_modifier_log.md) | Implement modifier log (`clog`) writing | Medium | Done | None | #18 |
| [CS-10](CS-10_move_old_position.md) | MOVE command show old position | Low | Done | None | #10 |
| [CS-11](CS-11_penalty_notice_text.md) | Penalty notice distinguish privmsg vs notice | Low | Done | None | #19 |
| [CS-12](CS-12_ctcp_version.md) | Respond to CTCP VERSION | Low | Rejected | Upstream: configurable VERSION response in Marv | #5 |
| [CS-13](CS-13_info_missing_fields.md) | INFO command missing admin stats | Low | Superseded by CS-17 | Marv stats API (bytes, queue) | #9 |
| [CS-14](CS-14_upgrade_marv_050.md) | Upgrade Marv submodule to v0.5.0 | Medium | Not started | None | — |
| [CS-15](CS-15_ctcp_version_config.md) | CTCP VERSION via Marv config | Low | Not started | CS-14 | #5 |
| [CS-16](CS-16_clearq_real_impl.md) | CLEARQ — use real queue API | Medium | Not started | CS-14 | — |
| [CS-17](CS-17_info_stats.md) | INFO — add uptime, bytes, queue stats | Low | Not started | CS-14 | #9 |
| [CS-18](CS-18_rehash_options_monitor.md) | REHASH — live config reload | Low | Not started | CS-14 | — |

## Dependency notes

- **CS-01 and CS-03** both add constructor parameters to `AdminCommandHandlers`.
  Implement together or sequentially to avoid merge conflicts.
- **CS-02** adds a constructor parameter to `PlayerCommandHandlers`.
- **CS-06** requires `SendAndAwaitAsync` ENDOF fallback — now available in
  Marv v0.5.0 (CS-14).
- **CS-12** rejected — upstream `CtcpVersionResponse` now available in v0.5.0.
  See CS-15 for the config-only solution.
- **CS-13** superseded by CS-17 — `IBotStatistics` and queue API now available
  in Marv v0.5.0.
- **CS-14 through CS-18** all depend on the Marv v0.5.0 upgrade (CS-14 first).

## Suggested implementation order

1. **CS-05** — one-line fix, highest impact (ghost players after restart)
2. **CS-01 + CS-03** — batch the `AdminCommandHandlers` DI changes together
3. **CS-02** — standalone `PlayerCommandHandlers` DI change
4. **CS-08** — trivial config addition
5. **CS-10, CS-11** — small output fixes
6. **CS-07** — ad ban logic, self-contained
7. **CS-04** — largest change, new logic in `MovementEngine`
8. **CS-09** — new class + wiring across multiple engines
9. **CS-14** — Marv v0.5.0 upgrade (unblocks everything below)
10. **CS-15** — CTCP VERSION config (config-only, no code)
11. **CS-16** — CLEARQ real implementation
12. **CS-17** — INFO stats (replaces CS-13)
13. **CS-18** — REHASH live config reload
14. **CS-06** — auto-login on reconnect (now unblocked)
