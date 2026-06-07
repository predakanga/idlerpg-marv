using Marv.Plugins.IdleRpg.Models;

namespace Marv.Plugins.IdleRpg.Persistence;

/// <summary>
/// Loads and saves the player database in the original IdleRPG tab-separated format.
/// The file has a comment header line followed by one line per player with 32 fields.
/// </summary>
public static class PlayerDatabase
{
    private const int FieldCount = 32;

    private static readonly string HeaderLine = string.Join("\t",
        "# username", "pass", "is admin", "level", "class", "next ttl",
        "nick", "userhost", "online", "idled", "x pos", "y pos",
        "pen_mesg", "pen_nick", "pen_part", "pen_kick", "pen_quit",
        "pen_quest", "pen_logout", "created", "last login",
        "amulet", "charm", "helm", "boots", "gloves", "ring",
        "leggings", "shield", "tunic", "weapon", "alignment");

    /// <summary>
    /// Loads players from the database file. Returns an empty dictionary
    /// if the file does not exist.
    /// </summary>
    /// <param name="path">Path to the player database file.</param>
    /// <returns>Dictionary of players keyed by character name.</returns>
    public static Dictionary<string, Player> Load(string path)
    {
        var players = new Dictionary<string, Player>();

        if (!File.Exists(path))
            return players;

        foreach (var line in File.ReadLines(path))
        {
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#'))
                continue;

            var fields = line.Split('\t');
            if (fields.Length != FieldCount)
                throw new InvalidDataException(
                    $"Expected {FieldCount} fields but got {fields.Length} in player DB line: {fields[0]}");

            var player = ParsePlayer(fields);
            players[player.Name] = player;
        }

        return players;
    }

    /// <summary>
    /// Saves the player database to disk, matching the original format exactly.
    /// </summary>
    public static void Save(string path, IReadOnlyDictionary<string, Player> players)
    {
        using var writer = new StreamWriter(path);
        writer.WriteLine(HeaderLine);

        foreach (var (_, player) in players)
        {
            if (player.Next == 0 && player.Level == 0 && string.IsNullOrEmpty(player.Pass))
                continue;

            writer.WriteLine(FormatPlayer(player));
        }
    }

    private static Player ParsePlayer(string[] f)
    {
        return new Player
        {
            Name = f[0],
            Pass = f[1],
            IsAdmin = f[2] != "0",
            Level = int.Parse(f[3]),
            Class = f[4],
            Next = long.Parse(f[5]),
            Nick = f[6],
            UserHost = f[7],
            Online = f[8] != "0",
            Idled = long.Parse(f[9]),
            X = int.Parse(f[10]),
            Y = int.Parse(f[11]),
            PenMesg = long.Parse(f[12]),
            PenNick = long.Parse(f[13]),
            PenPart = long.Parse(f[14]),
            PenKick = long.Parse(f[15]),
            PenQuit = long.Parse(f[16]),
            PenQuest = long.Parse(f[17]),
            PenLogout = long.Parse(f[18]),
            Created = long.Parse(f[19]),
            LastLogin = long.Parse(f[20]),
            Items = new Dictionary<ItemSlot, ItemLevel>
            {
                [ItemSlot.Amulet] = ItemLevel.Parse(f[21]),
                [ItemSlot.Charm] = ItemLevel.Parse(f[22]),
                [ItemSlot.Helm] = ItemLevel.Parse(f[23]),
                [ItemSlot.Boots] = ItemLevel.Parse(f[24]),
                [ItemSlot.Gloves] = ItemLevel.Parse(f[25]),
                [ItemSlot.Ring] = ItemLevel.Parse(f[26]),
                [ItemSlot.Leggings] = ItemLevel.Parse(f[27]),
                [ItemSlot.Shield] = ItemLevel.Parse(f[28]),
                [ItemSlot.Tunic] = ItemLevel.Parse(f[29]),
                [ItemSlot.Weapon] = ItemLevel.Parse(f[30]),
            },
            Alignment = AlignmentExtensions.ParseAlignment(f[31]),
        };
    }

    private static string FormatPlayer(Player p)
    {
        return string.Join("\t",
            p.Name,
            p.Pass,
            p.IsAdmin ? "1" : "0",
            p.Level,
            p.Class,
            p.Next,
            p.Nick,
            p.UserHost,
            p.Online ? "1" : "0",
            p.Idled,
            p.X,
            p.Y,
            p.PenMesg,
            p.PenNick,
            p.PenPart,
            p.PenKick,
            p.PenQuit,
            p.PenQuest,
            p.PenLogout,
            p.Created,
            p.LastLogin,
            p.Items[ItemSlot.Amulet],
            p.Items[ItemSlot.Charm],
            p.Items[ItemSlot.Helm],
            p.Items[ItemSlot.Boots],
            p.Items[ItemSlot.Gloves],
            p.Items[ItemSlot.Ring],
            p.Items[ItemSlot.Leggings],
            p.Items[ItemSlot.Shield],
            p.Items[ItemSlot.Tunic],
            p.Items[ItemSlot.Weapon],
            p.Alignment.ToCode());
    }
}
