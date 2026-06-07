using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Persistence;
using Xunit;

namespace Marv.Plugins.IdleRpg.Tests.Persistence;

public class PlayerDatabaseTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), $"idlerpg-test-{Guid.NewGuid():N}");

    public PlayerDatabaseTests()
    {
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, true);
    }

    private string TempFile(string name) => Path.Combine(_tempDir, name);

    [Fact]
    public void Load_NonexistentFile_ReturnsEmpty()
    {
        var result = PlayerDatabase.Load(TempFile("nope.db"));
        Assert.Empty(result);
    }

    [Fact]
    public void RoundTrip_PreservesAllFields()
    {
        var player = new Player
        {
            Name = "TestUser",
            Pass = "abCDEFghij",
            IsAdmin = true,
            Level = 42,
            Class = "Wizard of Oz",
            Next = 123456,
            Nick = "testnick",
            UserHost = "testnick!user@host.com",
            Online = true,
            Idled = 9999,
            X = 100,
            Y = 200,
            PenMesg = 10,
            PenNick = 20,
            PenPart = 30,
            PenKick = 40,
            PenQuit = 50,
            PenQuest = 60,
            PenLogout = 70,
            Created = 1700000000,
            LastLogin = 1700001000,
            Alignment = Alignment.Evil,
        };
        player.Items[ItemSlot.Weapon] = new ItemLevel(150, 'd');
        player.Items[ItemSlot.Helm] = new ItemLevel(50, 'a');

        var players = new Dictionary<string, Player> { [player.Name] = player };
        var path = TempFile("test.db");

        PlayerDatabase.Save(path, players);
        var loaded = PlayerDatabase.Load(path);

        Assert.Single(loaded);
        var p = loaded["TestUser"];
        Assert.Equal("TestUser", p.Name);
        Assert.Equal("abCDEFghij", p.Pass);
        Assert.True(p.IsAdmin);
        Assert.Equal(42, p.Level);
        Assert.Equal("Wizard of Oz", p.Class);
        Assert.Equal(123456, p.Next);
        Assert.Equal("testnick", p.Nick);
        Assert.Equal("testnick!user@host.com", p.UserHost);
        Assert.True(p.Online);
        Assert.Equal(9999, p.Idled);
        Assert.Equal(100, p.X);
        Assert.Equal(200, p.Y);
        Assert.Equal(10, p.PenMesg);
        Assert.Equal(20, p.PenNick);
        Assert.Equal(30, p.PenPart);
        Assert.Equal(40, p.PenKick);
        Assert.Equal(50, p.PenQuit);
        Assert.Equal(60, p.PenQuest);
        Assert.Equal(70, p.PenLogout);
        Assert.Equal(1700000000, p.Created);
        Assert.Equal(1700001000, p.LastLogin);
        Assert.Equal(Alignment.Evil, p.Alignment);
        Assert.Equal(new ItemLevel(150, 'd'), p.Items[ItemSlot.Weapon]);
        Assert.Equal(new ItemLevel(50, 'a'), p.Items[ItemSlot.Helm]);
        Assert.Equal(new ItemLevel(0), p.Items[ItemSlot.Ring]);
    }

    [Fact]
    public void Load_SkipsCommentLines()
    {
        var path = TempFile("comments.db");
        var header = string.Join("\t",
            "# username", "pass", "is admin", "level", "class", "next ttl",
            "nick", "userhost", "online", "idled", "x pos", "y pos",
            "pen_mesg", "pen_nick", "pen_part", "pen_kick", "pen_quit",
            "pen_quest", "pen_logout", "created", "last login",
            "amulet", "charm", "helm", "boots", "gloves", "ring",
            "leggings", "shield", "tunic", "weapon", "alignment");
        File.WriteAllText(path, header + "\n");

        var result = PlayerDatabase.Load(path);
        Assert.Empty(result);
    }

    [Fact]
    public void Save_MultiplePlayersAllPersisted()
    {
        var players = new Dictionary<string, Player>
        {
            ["Alice"] = new Player { Name = "Alice", Pass = "xx", Level = 10, Class = "Warrior", Next = 100, Created = 1, LastLogin = 1 },
            ["Bob"] = new Player { Name = "Bob", Pass = "yy", Level = 5, Class = "Mage", Next = 200, Created = 2, LastLogin = 2 },
        };

        var path = TempFile("multi.db");
        PlayerDatabase.Save(path, players);
        var loaded = PlayerDatabase.Load(path);

        Assert.Equal(2, loaded.Count);
        Assert.True(loaded.ContainsKey("Alice"));
        Assert.True(loaded.ContainsKey("Bob"));
    }
}
