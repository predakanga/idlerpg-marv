using Marv.Core;
using Marv.Plugins.IdleRpg.Engine;
using Marv.Plugins.IdleRpg.Services;
using Microsoft.Extensions.Options;

namespace Marv.Plugins.IdleRpg.Tests.Services;

/// <summary>Factory methods for constructing services with IOptions wrappers in tests.</summary>
public static class TestFactory
{
    public static IOptions<IdleRpgConfig> Opts(IdleRpgConfig config) => Options.Create(config);

    public static IOptions<MarvConfiguration> MarvOpts(string nick = "IdleBot") =>
        Options.Create(new MarvConfiguration { Nick = nick });

    public static LevelCalculator LevelCalc(IdleRpgConfig config) => new(Opts(config));

    public static PenaltyCalculator PenaltyCalc(LevelCalculator levelCalc, IdleRpgConfig config) =>
        new(levelCalc, Opts(config));

    public static ModifierLog ModLog(IdleRpgConfig? config = null) =>
        new(Opts(config ?? new IdleRpgConfig()));

    public static PlayerRepository Repo(params Marv.Plugins.IdleRpg.Models.Player[] players)
    {
        var dict = players.ToDictionary(p => p.Name);
        return new PlayerRepository(new InMemoryPlayerStore(dict));
    }

    public static PlayerRepository EmptyRepo() => new(new InMemoryPlayerStore());

    public static MapItemManager MapItems(IGameClock? clock = null) =>
        new(new InMemoryItemStore(), clock ?? new TestGameClock());

    public static EventTextLoader.EventTexts EmptyTexts() => new([], [], []);
}
