# Change Specifications Index

## Bug fixes and Perl parity (CS-01 – CS-18)

Derived from [perl-audit.md](../perl-audit.md) — a line-by-line comparison of
`bot.pl` against the C# port.

| Spec | Title | Severity | Status | Dependencies | Audit issues |
|------|-------|----------|--------|--------------|--------------|
| [CS-01](CS-01_hog_command_call_hog.md) | HOG command must call `HandOfGod()` | HIGH | Done | None | #7 |
| [CS-02](CS-02_logout_quest_penalty.md) | LOGOUT must trigger quest penalty check | HIGH | Done | None | #8 |
| [CS-03](CS-03_pit_command_collision_fight.md) | PIT command must call `CollisionFight()` | HIGH | Done | None | #11 |
| [CS-04](CS-04_map_item_pickup.md) | Players must pick up items from the map | HIGH | Done | None | #13, #16 |
| [CS-05](CS-05_clear_online_on_load.md) | Clear Online flags on initial load | HIGH | **Done** | None | #15 |
| [CS-06](CS-06_who_based_autologin.md) | Auto-login on reconnect | Medium | **Done** | CS-14 (Marv v0.5.0 — SendAndAwaitAsync fallback now available) | #2, #4 |
| [CS-07](CS-07_adban_okurl_and_limit.md) | Ad ban OkUrl whitelist | Medium | Done | None | #12 |
| [CS-08](CS-08_rpitembase_config.md) | Add `RpItemBase` config for item degradation | Medium | Done | None | #14 |
| [CS-09](CS-09_modifier_log.md) | Implement modifier log (`clog`) writing | Medium | Done | None | #18 |
| [CS-10](CS-10_move_old_position.md) | MOVE command show old position | Low | Done | None | #10 |
| [CS-11](CS-11_penalty_notice_text.md) | Penalty notice distinguish privmsg vs notice | Low | Done | None | #19 |
| [CS-12](CS-12_ctcp_version.md) | Respond to CTCP VERSION | Low | Rejected | Upstream: configurable VERSION response in Marv | #5 |
| [CS-13](CS-13_info_missing_fields.md) | INFO command missing admin stats | Low | Superseded by CS-17 | Marv stats API (bytes, queue) | #9 |
| [CS-14](CS-14_upgrade_marv_050.md) | Upgrade Marv submodule to v0.5.0 | Medium | **Done** | None | — |
| [CS-15](CS-15_ctcp_version_config.md) | CTCP VERSION via Marv config | Low | **Done** | CS-14 | #5 |
| [CS-16](CS-16_clearq_real_impl.md) | CLEARQ — use real queue API | Medium | **Done** | CS-14 | — |
| [CS-17](CS-17_info_stats.md) | INFO — add uptime, bytes, queue stats | Low | **Done** | CS-14 | #9 |
| [CS-18](CS-18_rehash_options_monitor.md) | REHASH — explicit config reload | Low | **Done** | CS-14 | — |

### Dependency notes (CS-01 – CS-18)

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

---

## Architecture refactoring (CS-19 – CS-34)

Derived from [architecture-ideal.md](../architecture-ideal.md) — an idealized
architecture targeting maintainability, readability, and understandability.
See also [architecture.md](../architecture.md) for the current architecture.

| Spec | Title | Severity | Status | Dependencies |
|------|-------|----------|--------|--------------|
| [CS-19](CS-19_extract_igameclock.md) | Extract `IGameClock` | Medium | **Done** | None |
| [CS-20](CS-20_extract_ichannel_messenger.md) | Extract `IChannelMessenger` | Medium | **Done** | None |
| [CS-21](CS-21_extract_password_service.md) | Extract `PasswordService` | Low | **Done** | None |
| [CS-22](CS-22_extract_channel_netsplit_trackers.md) | Extract `ChannelTracker` + `NetsplitTracker` | Medium | **Done** | None |
| [CS-23](CS-23_extract_player_repository.md) | Extract `PlayerRepository` | Medium | **Done** | CS-22 |
| [CS-24](CS-24_persistence_interfaces.md) | Interface-wrap persistence | Low | **Done** | None |
| [CS-25](CS-25_pure_calculators.md) | Pure-ify calculators | Medium | **Done** | CS-23 |
| [CS-26](CS-26_combat_result_type.md) | Extract `CombatResult` + refactor `CombatEngine` | Medium | **Done** | CS-25 |
| [CS-27](CS-27_split_event_engine.md) | Split `EventEngine` | Medium | **Done** | CS-20 |
| [CS-28](CS-28_dedup_movement_engine.md) | Deduplicate `MovementEngine` | Low | **Done** | CS-26 |
| [CS-29](CS-29_quest_state_enum.md) | Add `QuestState` enum | Low | **Done** | None |
| [CS-30](CS-30_split_player_commands.md) | Split `PlayerCommandHandlers` | Medium | **Done** | CS-20, CS-21, CS-23 |
| [CS-31](CS-31_split_admin_commands.md) | Split `AdminCommandHandlers` | Medium | **Done** | CS-20, CS-21, CS-23, CS-24 |
| [CS-32](CS-32_split_channel_event_handlers.md) | Split `ChannelEventHandlers` | Low | **Done** | CS-22 |
| [CS-33](CS-33_plugin_command_registry.md) | DI + handler groups | Low | **Done** | CS-30, CS-31, CS-32; Marv v0.6.0 |
| [CS-34](CS-34_dissolve_gamestate.md) | Dissolve `GameState` | Medium | **Done** | CS-19, CS-20, CS-22, CS-23, CS-25 |

### Dependency graph (CS-19 – CS-34)

```
CS-19 (IGameClock)          ──┐
CS-20 (IChannelMessenger)   ──┤
CS-21 (PasswordService)     ──┤── foundation: independent, any order
CS-22 (Channel/Netsplit)    ──┤
CS-24 (Persistence ifaces)  ──┘
CS-29 (QuestState enum)     ──── independent, small
         │
CS-23 (PlayerRepository)   ←── benefits from CS-22
         │
CS-25 (Pure calculators)   ←── benefits from CS-23
         │
CS-26 (CombatResult)       ←── depends on CS-25
CS-27 (Split EventEngine)  ←── depends on CS-20
CS-28 (Dedup Movement)     ←── depends on CS-26
         │
CS-30 (Split Player cmds)  ←── depends on CS-20, CS-21, CS-23
CS-31 (Split Admin cmds)   ←── depends on CS-20, CS-21, CS-23, CS-24
CS-32 (Split Event hdlrs)  ←── depends on CS-22
         │
CS-33 (Plugin registry)    ←── depends on CS-30, CS-31, CS-32
CS-34 (Dissolve GameState) ←── depends on CS-19, CS-20, CS-22, CS-23, CS-25
```

### Suggested implementation order (CS-19 – CS-34)

**Phase 1 — Foundation services** (no interdependencies):
1. **CS-19** — `IGameClock` (small, enables testable time everywhere)
2. **CS-20** — `IChannelMessenger` (highest deduplication impact)
3. **CS-21** — `PasswordService` (small, self-contained extraction)
4. **CS-22** — `ChannelTracker` + `NetsplitTracker`
5. **CS-24** — Persistence interfaces
6. **CS-29** — `QuestState` enum (independent model fix)

**Phase 2 — Core refactors** (build on phase 1):
7. **CS-23** — `PlayerRepository` (largest single change)
8. **CS-25** — Pure calculators
9. **CS-27** — Split `EventEngine`
10. **CS-26** — `CombatResult` type
11. **CS-28** — Deduplicate `MovementEngine`

**Phase 3 — Structural splits** (build on phases 1–2):
12. **CS-30** — Split player commands
13. **CS-31** — Split admin commands
14. **CS-32** — Split event handlers

**Phase 4 — Cleanup**:
15. **CS-33** — Plugin command registry (optional)
16. **CS-34** — Dissolve `GameState`
