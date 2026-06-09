# CS-08: Add RpItemBase config for item degradation scaling

**Audit issue:** #14
**Severity:** Medium
**Perl ref:** line 1568

## Problem

Perl uses `$opts{rpitembase}` to scale item degradation TTL independently of
player leveling. The C# `GameClock.ProcessItems` (line 226) uses
`_config.RpBase` instead, tying item degradation rate to player leveling rate.

In the Perl config, `rpitembase` defaults to 600 (same as `rpbase`), so the
default behavior matches. But server operators who set different values will
see different item degradation rates.

## Required changes

### `src/IdleRpgConfig.cs`

Add:
```csharp
/// <summary>Base time in seconds for item degradation on the map (default 600).</summary>
public int RpItemBase { get; set; } = 600;
```

### `src/Engine/GameClock.cs`

In `ProcessItems` (line 226), change:
```csharp
var ttl = (long)(_config.RpBase * _state.LevelCalc.Ttl(item.Level.Level) / 600.0);
```
to:
```csharp
var ttl = (long)(_config.RpItemBase * _state.LevelCalc.Ttl(item.Level.Level) / 600.0);
```

### Tests

- With `RpItemBase = 600` and `RpBase = 600`: behavior unchanged.
- With `RpItemBase = 1200` and `RpBase = 600`: items degrade at half the
  rate.
