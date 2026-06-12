using Marv.Plugins.IdleRpg.Models;
using Microsoft.Extensions.Options;

namespace Marv.Plugins.IdleRpg.Persistence;

/// <summary>TSV file-backed implementation of <see cref="IItemStore"/>.</summary>
public sealed class TsvItemStore : IItemStore
{
    private readonly string _path;

    /// <summary>Creates a store backed by the configured item database file path.</summary>
    public TsvItemStore(IOptions<IdleRpgConfig> config) => _path = config.Value.ItemDbFile;

    /// <inheritdoc />
    public Dictionary<string, List<MapItem>> Load(long currentTime) => ItemDatabase.Load(_path, currentTime);

    /// <inheritdoc />
    public void Save(Dictionary<string, List<MapItem>> items, long currentTime) => ItemDatabase.Save(_path, items, currentTime);
}
