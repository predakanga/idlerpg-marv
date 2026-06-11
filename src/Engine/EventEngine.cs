using Marv.Core.Platform;
using Marv.Plugins.IdleRpg.Models;

namespace Marv.Plugins.IdleRpg.Engine;

/// <summary>
/// Implements the random event system: Hand of God, calamity, godsend,
/// goodness, evilness, and war. Also handles item finding/exchange on level-up.
/// </summary>
public sealed class EventEngine
{
    private readonly GameState _state;
    private readonly IdleRpgConfig _config;
    private readonly IBot _bot;

    private List<string> _calamityTexts = [];
    private List<string> _godsendTexts = [];

    /// <summary>Creates a new event engine.</summary>
    public EventEngine(GameState state, IdleRpgConfig config, IBot bot)
    {
        _state = state;
        _config = config;
        _bot = bot;
    }

    /// <summary>Loads event text from the events file.</summary>
    public void LoadEvents()
    {
        _calamityTexts = [];
        _godsendTexts = [];

        if (!File.Exists(_config.EventsFile))
            return;

        foreach (var line in File.ReadLines(_config.EventsFile))
        {
            if (line.StartsWith("C "))
                _calamityTexts.Add(line[2..]);
            else if (line.StartsWith("G "))
                _godsendTexts.Add(line[2..]);
        }
    }

    private Task ChanMsg(string text, CancellationToken ct) =>
        (_state.SilentMode & 1) != 0
            ? Task.CompletedTask
            : _bot.SendMessageAsync(_config.BotChan, text, ct);

    private Task LoggedChanMsg(string text, CancellationToken ct)
    {
        _state.ModLog.Append(text);
        return ChanMsg(text, ct);
    }

    private Task Notice(string nick, string text, CancellationToken ct) =>
        _bot.SendNoticeAsync(nick, text, ct);

    /// <summary>Hand of God: random player gains or loses 5-75% of TTL.</summary>
    public async Task HandOfGod(CancellationToken ct)
    {
        var online = _state.Players.Values.Where(p => p.Online).ToList();
        if (online.Count == 0) return;

        var player = online[_state.Rng.Next(online.Count)];
        var win = _state.Rng.Next(5) != 0;
        var time = (long)((5 + _state.Rng.Next(71)) / 100.0 * player.Next);

        if (win)
        {
            await LoggedChanMsg($"Verily I say unto thee, the Heavens have burst forth, and the blessed hand of God carried {player.Name} {DurationFormatter.Format(time)} toward level {player.Level + 1}.", ct);
            player.Next -= time;
        }
        else
        {
            await LoggedChanMsg($"Thereupon He stretched out His little finger among them and consumed {player.Name} with fire, slowing the heathen {DurationFormatter.Format(time)} from level {player.Level + 1}.", ct);
            player.Next += time;
        }

        await ChanMsg($"{player.Name} reaches next level in {DurationFormatter.Format(player.Next)}.", ct);
    }

    /// <summary>Calamity: random bad event (90% text, 10% item degradation).</summary>
    public async Task Calamity(CancellationToken ct)
    {
        var online = _state.Players.Values.Where(p => p.Online).ToList();
        if (online.Count == 0) return;

        var player = online[_state.Rng.Next(online.Count)];

        if (_state.Rng.Next(10) < 1)
        {
            await CalamityItem(player, ct);
        }
        else
        {
            var time = (long)((5 + _state.Rng.Next(8)) / 100.0 * player.Next);
            var text = PickRandom(_calamityTexts) ?? "experienced a terrible calamity";
            await LoggedChanMsg($"{player.Name} {text}. This terrible calamity has slowed them {DurationFormatter.Format(time)} from level {player.Level + 1}.", ct);
            player.Next += time;
            await ChanMsg($"{player.Name} reaches next level in {DurationFormatter.Format(player.Next)}.", ct);
        }
    }

    private async Task CalamityItem(Player player, CancellationToken ct)
    {
        var items = new[] { "amulet", "charm", "weapon", "tunic", "set of leggings", "shield" };
        var typeName = items[_state.Rng.Next(items.Length)];
        ItemSlotExtensions.TryParse(typeName, out var slot);

        var msg = typeName switch
        {
            "amulet" => $"{player.Name} fell, chipping the stone in his amulet! {player.Name}'s {typeName} loses 10% of its effectiveness.",
            "charm" => $"{player.Name} slipped and dropped his charm in a dirty bog! {player.Name}'s {typeName} loses 10% of its effectiveness.",
            "weapon" => $"{player.Name} left his weapon out in the rain to rust! {player.Name}'s {typeName} loses 10% of its effectiveness.",
            "tunic" => $"{player.Name} spilled a level 7 shrinking potion on his tunic! {player.Name}'s {typeName} loses 10% of its effectiveness.",
            "shield" => $"{player.Name}'s shield was damaged by a dragon's fiery breath! {player.Name}'s {typeName} loses 10% of its effectiveness.",
            _ => $"{player.Name} burned a hole through his leggings while ironing them! {player.Name}'s {typeName} loses 10% of its effectiveness.",
        };

        await LoggedChanMsg(msg, ct);

        var current = player.Items[slot];
        player.Items[slot] = new ItemLevel((int)(current.Level * 0.9), current.Tag);
    }

    /// <summary>Godsend: random good event (90% text, 10% item boost).</summary>
    public async Task Godsend(CancellationToken ct)
    {
        var online = _state.Players.Values.Where(p => p.Online).ToList();
        if (online.Count == 0) return;

        var player = online[_state.Rng.Next(online.Count)];

        if (_state.Rng.Next(10) < 1)
        {
            await GodsendItem(player, ct);
        }
        else
        {
            var time = (long)((5 + _state.Rng.Next(8)) / 100.0 * player.Next);
            var text = PickRandom(_godsendTexts) ?? "experienced a wondrous godsend";
            await LoggedChanMsg($"{player.Name} {text}! This wondrous godsend has accelerated them {DurationFormatter.Format(time)} towards level {player.Level + 1}.", ct);
            player.Next -= time;
            await ChanMsg($"{player.Name} reaches next level in {DurationFormatter.Format(player.Next)}.", ct);
        }
    }

    private async Task GodsendItem(Player player, CancellationToken ct)
    {
        var items = new[] { "amulet", "charm", "weapon", "tunic", "set of leggings", "shield" };
        var typeName = items[_state.Rng.Next(items.Length)];
        ItemSlotExtensions.TryParse(typeName, out var slot);

        var msg = typeName switch
        {
            "amulet" => $"{player.Name}'s amulet was blessed by a passing cleric! {player.Name}'s {typeName} gains 10% effectiveness.",
            "charm" => $"{player.Name}'s charm ate a bolt of lightning! {player.Name}'s {typeName} gains 10% effectiveness.",
            "weapon" => $"{player.Name} sharpened the edge of his weapon! {player.Name}'s {typeName} gains 10% effectiveness.",
            "tunic" => $"A magician cast a spell of Rigidity on {player.Name}'s tunic! {player.Name}'s {typeName} gains 10% effectiveness.",
            "shield" => $"{player.Name} reinforced his shield with a dragon's scales! {player.Name}'s {typeName} gains 10% effectiveness.",
            _ => $"The local wizard imbued {player.Name}'s pants with a Spirit of Fortitude! {player.Name}'s {typeName} gains 10% effectiveness.",
        };

        await LoggedChanMsg(msg, ct);

        var current = player.Items[slot];
        player.Items[slot] = new ItemLevel((int)(current.Level * 1.1), current.Tag);
    }

    /// <summary>Goodness: two good-aligned players pray, 5-12% TTL reduction.</summary>
    public async Task Goodness(CancellationToken ct)
    {
        var good = _state.Players.Values
            .Where(p => p.Online && p.Alignment == Alignment.Good)
            .ToList();
        if (good.Count < 2) return;

        while (good.Count > 2)
            good.RemoveAt(_state.Rng.Next(good.Count));

        var gain = 5 + _state.Rng.Next(8);
        await LoggedChanMsg($"{good[0].Name} and {good[1].Name} have not let the iniquities of evil men poison them. Together have they prayed to their god, and it is his light that now shines upon them. {gain}% of their time is removed from their clocks.", ct);

        good[0].Next = (long)(good[0].Next * (1 - gain / 100.0));
        good[1].Next = (long)(good[1].Next * (1 - gain / 100.0));

        await ChanMsg($"{good[0].Name} reaches next level in {DurationFormatter.Format(good[0].Next)}.", ct);
        await ChanMsg($"{good[1].Name} reaches next level in {DurationFormatter.Format(good[1].Next)}.", ct);
    }

    /// <summary>Evilness: evil player steals item (50%) or gets punished (50%).</summary>
    public async Task Evilness(CancellationToken ct)
    {
        var evil = _state.Players.Values
            .Where(p => p.Online && p.Alignment == Alignment.Evil)
            .ToList();
        if (evil.Count == 0) return;

        var me = evil[_state.Rng.Next(evil.Count)];

        if (_state.Rng.Next(2) < 1)
        {
            var goodPlayers = _state.Players.Values
                .Where(p => p.Online && p.Alignment == Alignment.Good)
                .ToList();
            if (goodPlayers.Count == 0) return;

            var target = goodPlayers[_state.Rng.Next(goodPlayers.Count)];
            var slot = ItemEngine.RandomSlot(_state.Rng);
            var typeName = slot.DisplayName();

            if (target.Items[slot].Level > me.Items[slot].Level)
            {
                var temp = me.Items[slot];
                me.Items[slot] = target.Items[slot];
                target.Items[slot] = temp;
                await LoggedChanMsg($"{me.Name} stole {target.Name}'s level {me.Items[slot].Level} {typeName} while they were sleeping! {me.Name} leaves his old level {target.Items[slot].Level} {typeName} behind, which {target.Name} then takes.", ct);
            }
            else
            {
                await Notice(me.Nick, $"You made to steal {target.Name}'s {typeName}, but realized it was lower level than your own. You creep back into the shadows.", ct);
            }
        }
        else
        {
            var gain = 1 + _state.Rng.Next(5);
            var penalty = (long)(me.Next * (gain / 100.0));
            await LoggedChanMsg($"{me.Name} is forsaken by his evil god. {DurationFormatter.Format(penalty)} is added to his clock.", ct);
            me.Next = (long)(me.Next * (1 + gain / 100.0));
            await ChanMsg($"{me.Name} reaches next level in {DurationFormatter.Format(me.Next)}.", ct);
        }
    }

    /// <summary>War: four quadrants battle by item sum.</summary>
    public async Task War(CancellationToken ct)
    {
        var online = _state.Players.Values.Where(p => p.Online).ToList();
        var quadrantName = new[] { "Northeast", "Southeast", "Southwest", "Northwest" };
        var quadrant = new Dictionary<string, int>();
        var sum = new long[5];

        foreach (var p in online)
        {
            var q = 4; // middle
            if (2 * p.Y + 1 < _config.MapY)
            {
                if (2 * p.X + 1 < _config.MapX) q = 3;
                if (2 * p.X + 1 > _config.MapX) q = 0;
            }
            else if (2 * p.Y + 1 > _config.MapY)
            {
                if (2 * p.X + 1 < _config.MapX) q = 2;
                if (2 * p.X + 1 > _config.MapX) q = 1;
            }
            quadrant[p.Name] = q;
            sum[q] += _state.ItemEngine.ItemSum(p);
        }

        var roll = new long[4];
        for (var i = 0; i < 4; i++)
            roll[i] = sum[i] > 0 ? _state.Rng.NextInt64(sum[i]) : 0;

        var isWinner = new bool[5];
        var isLoser = new bool[5];
        for (var i = 0; i < 4; i++)
        {
            isWinner[i] = roll[i] >= roll[(i + 1) % 4] && roll[i] >= roll[(i + 3) % 4];
            isLoser[i] = roll[i] < roll[(i + 1) % 4] && roll[i] < roll[(i + 3) % 4];
        }

        var winners = Enumerable.Range(0, 4).Where(i => isWinner[i])
            .Select(i => $"the {quadrantName[i]} [{roll[i]}/{sum[i]}]").Reverse().ToList();
        var losers = Enumerable.Range(0, 4).Where(i => isLoser[i])
            .Select(i => $"the {quadrantName[i]} [{roll[i]}/{sum[i]}]").Reverse().ToList();
        var neutrals = Enumerable.Range(0, 4).Where(i => !isWinner[i] && !isLoser[i])
            .Select(i => $"the {quadrantName[i]} [{roll[i]}/{sum[i]}]").Reverse().ToList();

        var winnerText = JoinTextList(winners);
        var loserText = JoinTextList(losers);
        var neutralText = JoinTextList(neutrals);

        if (!string.IsNullOrEmpty(winnerText))
            winnerText = $"has shown the power of {winnerText}";
        if (!string.IsNullOrEmpty(loserText))
            loserText = $"led {loserText} to perdition";
        if (!string.IsNullOrEmpty(neutralText))
            neutralText = $" The diplomacy of {neutralText} was admirable.";

        string msg;
        if (winnerText != "" && loserText != "")
            msg = $"The war between the four parts of the realm {winnerText}, whereas it {loserText}.{neutralText}";
        else if (winnerText == "" && loserText == "")
            msg = $"The war between the four parts of the realm was well-balanced.{neutralText}";
        else
            msg = $"The war between the four parts of the realm {winnerText}{loserText}.{neutralText}";

        await LoggedChanMsg(msg, ct);

        foreach (var p in online)
        {
            var q = quadrant[p.Name];
            if (q < 5 && isWinner[q])
                p.Next = (long)(p.Next / 2);
            if (q < 5 && isLoser[q])
                p.Next *= 2;
        }
    }

    /// <summary>Find an item for a player (called on level-up).</summary>
    public async Task FindItem(string username, CancellationToken ct)
    {
        var player = _state.Players[username];
        var slot = ItemEngine.RandomSlot(_state.Rng);
        var typeName = slot.DisplayName();
        var level = 1;

        for (var num = 1; num <= (int)(player.Level * 1.5); num++)
        {
            if (_state.Rng.NextDouble() < 1.0 / Math.Pow(1.4, num / 4.0))
                level = num;
        }

        // Check for unique items based on level thresholds
        if (player.Level >= 25 && _state.Rng.Next(40) < 1)
        {
            var ulevel = 50 + _state.Rng.Next(25);
            if (ulevel >= level && ulevel > player.Items[ItemSlot.Helm].Level)
            {
                await ExchangeItem(player, ItemSlot.Helm, new ItemLevel(ulevel, 'a'), ct);
                return;
            }
        }
        else if (player.Level >= 25 && _state.Rng.Next(40) < 1)
        {
            var ulevel = 50 + _state.Rng.Next(25);
            if (ulevel >= level && ulevel > player.Items[ItemSlot.Ring].Level)
            {
                await ExchangeItem(player, ItemSlot.Ring, new ItemLevel(ulevel, 'h'), ct);
                return;
            }
        }
        else if (player.Level >= 30 && _state.Rng.Next(40) < 1)
        {
            var ulevel = 75 + _state.Rng.Next(25);
            if (ulevel >= level && ulevel > player.Items[ItemSlot.Tunic].Level)
            {
                await ExchangeItem(player, ItemSlot.Tunic, new ItemLevel(ulevel, 'b'), ct);
                return;
            }
        }
        else if (player.Level >= 35 && _state.Rng.Next(40) < 1)
        {
            var ulevel = 100 + _state.Rng.Next(25);
            if (ulevel >= level && ulevel > player.Items[ItemSlot.Amulet].Level)
            {
                await ExchangeItem(player, ItemSlot.Amulet, new ItemLevel(ulevel, 'c'), ct);
                return;
            }
        }
        else if (player.Level >= 40 && _state.Rng.Next(40) < 1)
        {
            var ulevel = 150 + _state.Rng.Next(25);
            if (ulevel >= level && ulevel > player.Items[ItemSlot.Weapon].Level)
            {
                await ExchangeItem(player, ItemSlot.Weapon, new ItemLevel(ulevel, 'd'), ct);
                return;
            }
        }
        else if (player.Level >= 45 && _state.Rng.Next(40) < 1)
        {
            var ulevel = 175 + _state.Rng.Next(26);
            if (ulevel >= level && ulevel > player.Items[ItemSlot.Weapon].Level)
            {
                await ExchangeItem(player, ItemSlot.Weapon, new ItemLevel(ulevel, 'e'), ct);
                return;
            }
        }
        else if (player.Level >= 48 && _state.Rng.Next(40) < 1)
        {
            var ulevel = 250 + _state.Rng.Next(51);
            if (ulevel >= level && ulevel > player.Items[ItemSlot.Boots].Level)
            {
                await ExchangeItem(player, ItemSlot.Boots, new ItemLevel(ulevel, 'f'), ct);
                return;
            }
        }
        else if (player.Level >= 52 && _state.Rng.Next(40) < 1)
        {
            var ulevel = 300 + _state.Rng.Next(51);
            if (ulevel >= level && ulevel > player.Items[ItemSlot.Weapon].Level)
            {
                await ExchangeItem(player, ItemSlot.Weapon, new ItemLevel(ulevel, 'g'), ct);
                return;
            }
        }

        if (level > player.Items[slot].Level)
        {
            await ExchangeItem(player, slot, new ItemLevel(level), ct);
        }
        else
        {
            await Notice(player.Nick, $"You found a level {level} {typeName}. Your current {typeName} is level {player.Items[slot].Level}, so it seems Luck is against you. You toss the {typeName}.", ct);
            DropItem(player, slot, new ItemLevel(level));
        }
    }

    /// <summary>Exchanges a player's item, notifying them and dropping the old one on the map.</summary>
    public async Task ExchangeItem(Player player, ItemSlot slot, ItemLevel newLevel, CancellationToken ct)
    {
        var typeName = slot.DisplayName();
        var msg = newLevel.Tag switch
        {
            'a' => $"The light of the gods shines down upon you! You have found the level {newLevel.Level} Mattt's Omniscience Grand Crown! Your enemies fall before you as you anticipate their every move.",
            'b' => $"The light of the gods shines down upon you! You have found the level {newLevel.Level} Res0's Protectorate Plate Mail! Your enemies cower in fear as their attacks have no effect on you.",
            'c' => $"The light of the gods shines down upon you! You have found the level {newLevel.Level} Dwyn's Storm Magic Amulet! Your enemies are swept away by an elemental fury before the war has even begun",
            'd' => $"The light of the gods shines down upon you! You have found the level {newLevel.Level} Jotun's Fury Colossal Sword! Your enemies' hatred is brought to a quick end as you arc your wrist, dealing the crushing blow.",
            'e' => $"The light of the gods shines down upon you! You have found the level {newLevel.Level} Drdink's Cane of Blind Rage! Your enemies are tossed aside as you blindly swing your arm around hitting stuff.",
            'f' => $"The light of the gods shines down upon you! You have found the level {newLevel.Level} Mrquick's Magical Boots of Swiftness! Your enemies are left choking on your dust as you run from them very, very quickly.",
            'g' => $"The light of the gods shines down upon you! You have found the level {newLevel.Level} Jeff's Cluehammer of Doom! Your enemies are left with a sudden and intense clarity of mind... even as you relieve them of it.",
            'h' => $"The light of the gods shines down upon you! You have found the level {newLevel.Level} Juliet's Glorious Ring of Sparkliness! You enemies are blinded by both its glory and their greed as you bring desolation upon them.",
            _ => $"You found a level {newLevel} {typeName}! Your current {typeName} is only level {player.Items[slot].Level}, so it seems Luck is with you!",
        };

        await Notice(player.Nick, msg, ct);

        DropItem(player, slot, player.Items[slot]);
        player.Items[slot] = newLevel;
    }

    /// <summary>Drops an item on the map at the player's position.</summary>
    public void DropItem(Player player, ItemSlot slot, ItemLevel level)
    {
        if (level.Level <= 0) return;

        var key = $"{player.X}:{player.Y}";
        if (!_state.MapItems.TryGetValue(key, out var items))
        {
            items = [];
            _state.MapItems[key] = items;
        }

        items.Add(new MapItem
        {
            Type = slot,
            Level = level,
            LastTime = _state.Clock.Now,
        });
    }

    private string? PickRandom(List<string> texts)
    {
        if (texts.Count == 0) return null;
        return texts[_state.Rng.Next(texts.Count)];
    }

    private static string JoinTextList(List<string> items)
    {
        if (items.Count == 0) return "";
        var result = items[0];
        if (items.Count > 1)
            result = items[1] + " and " + result;
        for (var i = 2; i < items.Count; i++)
            result = items[i] + ", " + result;
        return result;
    }
}
