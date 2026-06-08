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

### `[OnInterval]` does not support runtime-configurable intervals
The `[OnInterval]` attribute requires a compile-time constant for
`Seconds` or `Minutes`. The original bot's `self_clock` interval is
configurable at runtime. This forces us to hardcode the interval value.
**Suggested:** Allow `[OnInterval]` to reference a config property name,
or provide a programmatic timer registration API on `MarvPlugin`.
