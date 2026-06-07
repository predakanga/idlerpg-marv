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
