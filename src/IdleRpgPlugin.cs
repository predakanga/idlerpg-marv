using Marv.Core.Platform;
using Marv.Core.Plugin;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Persistence;
using Marv.Plugins.IdleRpg.Security;
using Marv.Plugins.IdleRpg.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Marv.Plugins.IdleRpg;

/// <summary>
/// IdleRPG game plugin for Marv. Players level up by idling in an IRC channel;
/// talking, changing nicks, parting, and quitting all incur time penalties.
/// </summary>
public class IdleRpgPlugin : MarvPlugin
{
    private readonly GameClock _gameClock;

    /// <summary>
    /// Creates a new <see cref="IdleRpgPlugin"/> instance.
    /// </summary>
    public IdleRpgPlugin(
        IBot bot,
        IPluginActivator activator,
        ILoggerFactory loggerFactory,
        GameClock gameClock,
        NetsplitTracker netsplitTracker,
        PlayerRepository players)
        : base(bot, activator, loggerFactory)
    {
        _gameClock = gameClock;

        // Snapshot players that were online in the previous session for
        // WHO-based auto-login on reconnect, then clear their online flags.
        netsplitTracker.SnapshotOnlinePlayers(players);
    }

    /// <summary>
    /// Registers IdleRPG services into the DI container. Called by Marv
    /// during startup before the container is built.
    /// </summary>
    public static void ConfigureServices(IServiceCollection services)
    {
        // Singletons — persistent game state and stateless services
        services.AddSingleton<IPlayerStore, TsvPlayerStore>();
        services.AddSingleton<IItemStore, TsvItemStore>();
        services.AddSingleton<PlayerRepository>();
        services.AddSingleton<PasswordService>();
        services.AddSingleton<LevelCalculator>();
        services.AddSingleton<PenaltyCalculator>();
        services.AddSingleton<ModifierLog>();
        services.AddSingleton(sp =>
            EventTextLoader.Load(sp.GetRequiredService<IOptions<IdleRpgConfig>>().Value.EventsFile));
        services.AddSingleton<Random>();
        services.AddSingleton(sp =>
            sp.GetRequiredService<IOptions<IdleRpgConfig>>().Value);

        // Scoped — connection-scoped services (fresh each reconnect)
        services.AddScoped<IGameClock, SystemGameClock>();
        services.AddScoped<MapItemManager>();
        services.AddScoped<ChannelTracker>();
        services.AddScoped<NetsplitTracker>();
        services.AddScoped<IChannelMessenger, ChannelMessenger>();
        services.AddScoped<GameClock>();
        services.AddScoped<QuestEngine>();
        services.AddScoped<EventEngine>();
        services.AddScoped<CombatEngine>();
        services.AddScoped<MovementEngine>();
    }

    // --- Game tick ---

    /// <summary>Main game loop, equivalent to rpcheck() in the original.</summary>
    [OnInterval(Seconds = 3)]
    public async Task OnGameTick(CancellationToken ct)
    {
        await _gameClock.Tick(ct);
    }
}
