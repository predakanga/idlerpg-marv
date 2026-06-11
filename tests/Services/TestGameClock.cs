using Marv.Plugins.IdleRpg.Services;

namespace Marv.Plugins.IdleRpg.Tests.Services;

/// <summary>Controllable clock for deterministic tests.</summary>
public sealed class TestGameClock : IGameClock
{
    public long Now { get; set; } = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
}
