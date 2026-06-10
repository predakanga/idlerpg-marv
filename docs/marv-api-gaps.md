# Marv API Gaps

Deficiencies and missing features encountered during the IdleRPG port,
for later upstream improvement.

<!-- Format: ### Title, description of the gap, suggested fix -->

### ~~No bot uptime or traffic statistics~~ — resolved in v0.5.0
Resolved by `IBotStatistics` interface (`IBot.Statistics`). See CS-17.

### Handler groups created via DI only
Handler groups (`[HandlerGroup]`) are instantiated via
`IPluginActivator.CreateInstance<T>()`, which means they can only receive
DI-registered services in their constructor. Plugin-internal state objects
(like our `GameState`) cannot be injected. This forces command handlers to
either live on the plugin class itself or use a delegate pattern.
**Suggested:** Allow handler groups to receive the owning plugin instance,
or let the plugin register additional services before handler group
discovery.

### ~~No outgoing message queue access~~ — resolved in v0.5.0
Resolved by `IBot.OutboundQueueCount` and `ClearOutboundQueueAsync`. See CS-16.

### ~~No config hot-reload mechanism for plugins~~ — resolved in v0.5.0
Resolved by `reloadOnChange: true` enabling `IOptionsMonitor<T>.OnChange`.
See CS-18.

### ~~Configurable CTCP VERSION response~~ — resolved in v0.5.0
Resolved by `CtcpVersionResponse` config property in `MarvConfiguration`.
See CS-15.

### ~~`SendAndAwaitAsync` should fall back when `labeled-response` is unavailable~~ — resolved in v0.5.0
Resolved by ENDOF* fallback for commands with known terminators (WHO, WHOIS,
LIST, NAMES, etc.). See CS-06.

### `userhost-in-names` capability not exposed
If the IRC server supports the IRCv3 `userhost-in-names` capability,
NAMES replies (353) include `user@host` for each nick. Marv should
negotiate this capability and expose the extended information in its
channel member tracking or via a queryable API. This would allow
plugins to match users by hostmask without issuing WHO commands.
**Suggested:** Negotiate `userhost-in-names` during capability
negotiation and populate `IChannel.Members` with full hostmask data.

### `[OnInterval]` does not support runtime-configurable intervals
The `[OnInterval]` attribute requires a compile-time constant for
`Seconds` or `Minutes`. The original bot's `self_clock` interval is
configurable at runtime. This forces us to hardcode the interval value.
**Suggested:** Allow `[OnInterval]` to reference a config property name,
or provide a programmatic timer registration API on `MarvPlugin`.
