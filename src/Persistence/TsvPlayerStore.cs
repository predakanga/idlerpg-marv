using Marv.Plugins.IdleRpg.Models;

namespace Marv.Plugins.IdleRpg.Persistence;

/// <summary>TSV file-backed implementation of <see cref="IPlayerStore"/>.</summary>
public sealed class TsvPlayerStore : IPlayerStore
{
    private readonly string _path;

    /// <summary>Creates a store backed by the given file path.</summary>
    public TsvPlayerStore(string path) => _path = path;

    /// <inheritdoc />
    public Dictionary<string, Player> Load() => PlayerDatabase.Load(_path);

    /// <inheritdoc />
    public void Save(Dictionary<string, Player> players) => PlayerDatabase.Save(_path, players);
}
