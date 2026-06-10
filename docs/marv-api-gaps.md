# Marv API Gaps

Deficiencies and missing features encountered during the IdleRPG port,
for later upstream improvement.

<!-- Format: ### Title, description of the gap, suggested fix -->

### No bot uptime or traffic statistics
The admin INFO command in the original bot reports bytes sent/received,
uptime, and outgoing queue size. Marv's `IBot` does not expose any of
these metrics. **Suggested:** Add `Uptime`, `BytesSent`, `BytesReceived`
properties to `IBot`, or a separate `IBotStatistics` service.

### Handler groups created via DI only
Handler groups (`[HandlerGroup]`) are instantiated via
`IPluginActivator.CreateInstance<T>()`, which means they can only receive
DI-registered services in their constructor. Plugin-internal state objects
(like our `GameState`) cannot be injected. This forces command handlers to
either live on the plugin class itself or use a delegate pattern.
**Suggested:** Allow handler groups to receive the owning plugin instance,
or let the plugin register additional services before handler group
discovery.

### No outgoing message queue access
The original bot's CLEARQ command clears the outgoing message queue.
Marv manages its own queue internally with no plugin-facing API to
inspect or clear it. **Suggested:** Expose queue length/clear methods
on `IBot`, or provide an `IMessageQueue` service.

### No config hot-reload mechanism for plugins
The original bot's REHASH command reloads the config file at runtime.
Marv's `IOptions<T>` binding is read-once at startup. **Suggested:**
Use `IOptionsMonitor<T>` or `IOptionsSnapshot<T>` to support config
reload without restart.

### Configurable CTCP VERSION response
Marv should handle CTCP VERSION replies at the framework level with a
configurable version string, rather than requiring each plugin to
implement its own CTCP handler. **Suggested:** Add a `VersionString`
property to bot configuration; Marv replies to `\x01VERSION\x01`
automatically using that value (or a sensible default).

### `SendAndAwaitAsync` should fall back when `labeled-response` is unavailable
`SendAndAwaitAsync` relies on IRCv3 `labeled-response` to correlate
request/reply pairs. When the server doesn't support this capability,
the method should fall back to matching replies by context (e.g.,
channel name for WHO, target for WHOIS) and collecting until the
terminal numeric (315 for WHO, 318 for WHOIS, etc.). Without this
fallback, plugins that need request/response pairing must implement
their own raw-numeric collection, which is fragile and duplicative.
**Suggested:** Add a fallback correlation strategy to `SendAndAwaitAsync`
keyed on command type, or expose a `SendAndCollectAsync` variant that
accepts a terminal-numeric predicate.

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
