using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Persistence;
using Xunit;

namespace Marv.Plugins.IdleRpg.Tests.Persistence;

public class ItemDatabaseTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), $"idlerpg-test-{Guid.NewGuid():N}");

    public ItemDatabaseTests()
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
        var result = ItemDatabase.Load(TempFile("nope.db"), 1000);
        Assert.Empty(result);
    }

    [Fact]
    public void RoundTrip_PreservesData()
    {
        var items = new Dictionary<string, List<MapItem>>
        {
            ["100:200"] =
            [
                new MapItem { Type = ItemSlot.Weapon, Level = new ItemLevel(50, 'd'), LastTime = 900 },
                new MapItem { Type = ItemSlot.Ring, Level = new ItemLevel(10), LastTime = 950 },
            ],
            ["300:400"] =
            [
                new MapItem { Type = ItemSlot.Boots, Level = new ItemLevel(25, 'f'), LastTime = 800 },
            ],
        };

        var path = TempFile("items.db");
        long currentTime = 1000;

        ItemDatabase.Save(path, items, currentTime);
        var loaded = ItemDatabase.Load(path, currentTime);

        Assert.Equal(2, loaded.Count);
        Assert.Equal(2, loaded["100:200"].Count);
        Assert.Single(loaded["300:400"]);

        var weapon = loaded["100:200"].First(i => i.Type == ItemSlot.Weapon);
        Assert.Equal(new ItemLevel(50, 'd'), weapon.Level);
        Assert.Equal(900, weapon.LastTime);

        var boots = loaded["300:400"][0];
        Assert.Equal(ItemSlot.Boots, boots.Type);
        Assert.Equal(new ItemLevel(25, 'f'), boots.Level);
        Assert.Equal(800, boots.LastTime);
    }

    [Fact]
    public void Load_SkipsCommentLines()
    {
        var path = TempFile("comments.db");
        File.WriteAllText(path, "# x pos\ty pos\ttype\tlevel\tage\n");

        var result = ItemDatabase.Load(path, 1000);
        Assert.Empty(result);
    }
}
