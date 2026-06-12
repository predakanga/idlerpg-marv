using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Persistence;

namespace Marv.Plugins.IdleRpg.Tests.Services;

/// <summary>In-memory player store for tests.</summary>
public sealed class InMemoryPlayerStore(Dictionary<string, Player>? players = null) : IPlayerStore
{
    public Dictionary<string, Player> Load() => players ?? [];
    public void Save(Dictionary<string, Player> data) { }
}
