using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Models;
using Xunit;

namespace Marv.Plugins.IdleRpg.Tests.Engine;

public class EventTextLoaderTests : IDisposable
{
    private readonly string _tempFile = Path.GetTempFileName();

    public void Dispose() => File.Delete(_tempFile);

    [Fact]
    public void Load_ParsesCalamityLines()
    {
        File.WriteAllText(_tempFile, "C fell into a pit\nC was struck by lightning\n");
        var result = EventTextLoader.Load(_tempFile);
        Assert.Equal(2, result.Calamities.Count);
        Assert.Equal("fell into a pit", result.Calamities[0]);
        Assert.Equal("was struck by lightning", result.Calamities[1]);
    }

    [Fact]
    public void Load_ParsesGodsendLines()
    {
        File.WriteAllText(_tempFile, "G found a holy grail\n");
        var result = EventTextLoader.Load(_tempFile);
        Assert.Single(result.Godsends);
        Assert.Equal("found a holy grail", result.Godsends[0]);
    }

    [Fact]
    public void Load_ParsesTimedQuestLines()
    {
        File.WriteAllText(_tempFile, "Q1 slay the dragon of the north\n");
        var result = EventTextLoader.Load(_tempFile);
        Assert.Single(result.Quests);
        Assert.Equal(QuestType.Timed, result.Quests[0].Type);
        Assert.Equal("slay the dragon of the north", result.Quests[0].Text);
        Assert.Null(result.Quests[0].P1);
        Assert.Null(result.Quests[0].P2);
    }

    [Fact]
    public void Load_ParsesMovementQuestLines()
    {
        File.WriteAllText(_tempFile, "Q2 10 20 30 40 find the lost temple\n");
        var result = EventTextLoader.Load(_tempFile);
        Assert.Single(result.Quests);
        Assert.Equal(QuestType.Movement, result.Quests[0].Type);
        Assert.Equal("find the lost temple", result.Quests[0].Text);
        Assert.Equal([10, 20], result.Quests[0].P1!);
        Assert.Equal([30, 40], result.Quests[0].P2!);
    }

    [Fact]
    public void Load_IgnoresMalformedLines()
    {
        File.WriteAllText(_tempFile, "X unknown prefix\nQ2 bad coords\nQ2 1 2 3\n");
        var result = EventTextLoader.Load(_tempFile);
        Assert.Empty(result.Calamities);
        Assert.Empty(result.Godsends);
        Assert.Empty(result.Quests);
    }

    [Fact]
    public void Load_MissingFile_ReturnsEmptyLists()
    {
        var result = EventTextLoader.Load("/nonexistent/path/events.txt");
        Assert.Empty(result.Calamities);
        Assert.Empty(result.Godsends);
        Assert.Empty(result.Quests);
    }

    [Fact]
    public void Load_MixedContent_ParsesAllTypes()
    {
        File.WriteAllText(_tempFile, "C bad thing\nG good thing\nQ1 quest text\nQ2 1 2 3 4 movement quest\n");
        var result = EventTextLoader.Load(_tempFile);
        Assert.Single(result.Calamities);
        Assert.Single(result.Godsends);
        Assert.Equal(2, result.Quests.Count);
    }
}
