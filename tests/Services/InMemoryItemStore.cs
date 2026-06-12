using Marv.Plugins.IdleRpg.Models;
using Marv.Plugins.IdleRpg.Persistence;

namespace Marv.Plugins.IdleRpg.Tests.Services;

/// <summary>In-memory item store for tests.</summary>
public sealed class InMemoryItemStore : IItemStore
{
    public Dictionary<string, List<MapItem>> Load(long now) => [];
    public void Save(Dictionary<string, List<MapItem>> items, long now) { }
}
