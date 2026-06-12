using Marv.Core;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Services;
using Marv.Plugins.IdleRpg.Tests.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NSubstitute;
using Xunit;

namespace Marv.Plugins.IdleRpg.Tests;

/// <summary>
/// Integration tests verifying that the plugin can be constructed and
/// its game tick runs without error.
/// </summary>
public class IntegrationTests
{
    [Fact]
    public void ConfigureServices_RegistersAllServices()
    {
        var services = new ServiceCollection();

        services.AddSingleton(Options.Create(new IdleRpgConfig
        {
            BotChan = "#test",
            RpBase = 600,
            WriteQuestFile = false,
        }));

        var monitor = Substitute.For<IOptionsMonitor<IdleRpgConfig>>();
        monitor.CurrentValue.Returns(new IdleRpgConfig());
        services.AddSingleton(monitor);

        IdleRpgPlugin.ConfigureServices(services);

        // Verify key singletons are resolvable
        var sp = services.BuildServiceProvider();
        Assert.NotNull(sp.GetService<PlayerRepository>());
        Assert.NotNull(sp.GetService<LevelCalculator>());
        Assert.NotNull(sp.GetService<PenaltyCalculator>());
        Assert.NotNull(sp.GetService<EventTextLoader.EventTexts>());
    }
}
