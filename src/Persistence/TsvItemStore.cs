using Marv.Plugins.IdleRpg.Models;

namespace Marv.Plugins.IdleRpg.Persistence;

/// <summary>TSV file-backed implementation of <see cref="IItemStore"/>.</summary>
public sealed class TsvItemStore : IItemStore
{
    private readonly string _path;

    /// <summary>Creates a store backed by the given file path.</summary>
    public TsvItemStore(string path) => _path = path;

    /// <inheritdoc />
    public Dictionary<string, List<MapItem>> Load(long currentTime) => ItemDatabase.Load(_path, currentTime);

    /// <inheritdoc />
    public void Save(Dictionary<string, List<MapItem>> items, long currentTime) => ItemDatabase.Save(_path, items, currentTime);
}
