# TODO

## Investigate widespread `botNick` injection

CS-34 dissolved `GameState` and replaced `PrimNick` with a `string botNick`
parameter (sourced from `MarvConfiguration.Nick`) injected into every class
that needs the bot's configured nickname. This results in many constructors
receiving the same string:

- `CombatEngine`
- `GameClock`
- `RegisterCommand`
- `NickChangeHandler`
- `QuitHandler`

Consider wrapping this in a small service (e.g. `BotIdentity`) or using
`IOptions<MarvConfiguration>` directly in each consumer to reduce the
number of primitive injections in the composition root.
