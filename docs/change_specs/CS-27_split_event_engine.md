# CS-27: Split `EventEngine`

**Severity:** Medium
**Category:** Refactoring — single responsibility
**Dependencies:** CS-20 (IChannelMessenger)

## Problem

`EventEngine` (468 lines) is the largest engine class. It combines five
distinct responsibilities:
1. Event text loading from file (`LoadEvents`)
2. Random events that modify TTL (HandOfGod, Calamity, Godsend, Goodness,
   Evilness, War)
3. Item finding on level-up (`FindItem`)
4. Item exchange between player and map (`ExchangeItem`, `DropItem`)
5. IRC messaging for all of the above

`QuestEngine.LoadQuests()` also loads from the same events file using a
separate parsing path, duplicating the file-reading pattern.

## Required changes

### New files

#### `src/Engine/EventTextLoader.cs`

Consolidates event text loading from `EventEngine.LoadEvents()` and
`QuestEngine.LoadQuests()` into a single class:

```csharp
public sealed class EventTextLoader
{
    public record EventTexts(
        IReadOnlyList<string> Calamities,
        IReadOnlyList<string> Godsends,
        IReadOnlyList<QuestTemplate> Quests);

    public record QuestTemplate(
        QuestType Type,
        string Text,
        int[]? P1,
        int[]? P2);

    public static EventTexts Load(string eventsFilePath);
}
```

Parses `C `, `G `, `Q1 `, `Q2 ` prefixed lines in one pass.

### `src/Engine/EventEngine.cs`

- Remove `LoadEvents()` method and `_calamityTexts` / `_godsendTexts`
  fields.
- Accept `IReadOnlyList<string> calamityTexts` and
  `IReadOnlyList<string> godsendTexts` via constructor (loaded by
  `EventTextLoader` and passed in from the plugin).
- The event methods (`HandOfGod`, `Calamity`, `Godsend`, `Goodness`,
  `Evilness`, `War`) stay in this class — splitting each into its own
  class would be over-decomposition for six methods that share the
  same dependencies and follow the same pattern.
- `FindItem`, `ExchangeItem`, `DropItem` also remain here for now.
  They are logically related to events (item finding happens on
  level-up, which is an event). Moving them to a separate
  `ItemExchanger` is optional and can be done later if the file
  grows again.
- Remove `PickRandom` helper — replace with a one-liner at call sites
  or a shared static utility if used elsewhere.
- Remove `JoinTextList` — used only in `War()`, keep as a private
  static method.

### `src/Engine/QuestEngine.cs`

- Remove `LoadQuests()` method and `_questTexts` field.
- Accept `IReadOnlyList<EventTextLoader.QuestTemplate> questTexts`
  via constructor.

### `src/IdleRpgPlugin.cs`

- Call `EventTextLoader.Load(_config.EventsFile)` once in the
  constructor.
- Pass the resulting lists to `EventEngine` and `QuestEngine`.
- Remove the separate `eventEngine.LoadEvents()` and
  `questEngine.LoadQuests()` calls.

### Tests

- `tests/Engine/EventTextLoaderTests.cs`:
  - Parses calamity lines (`C ` prefix).
  - Parses godsend lines (`G ` prefix).
  - Parses timed quest lines (`Q1 ` prefix).
  - Parses movement quest lines (`Q2 ` prefix with coordinates).
  - Ignores malformed lines.
  - Returns empty lists for missing file.
- Update existing `EventEngineTests` and `QuestEngineTests` to
  pass pre-loaded text lists instead of relying on file I/O.
