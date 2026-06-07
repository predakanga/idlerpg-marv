using Xunit;

namespace Marv.Plugins.IdleRpg.Tests;

public class SmokeTest
{
    [Fact]
    public void PluginType_Exists()
    {
        var type = typeof(IdleRpgPlugin);
        Assert.NotNull(type);
    }
}
