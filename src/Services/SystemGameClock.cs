namespace Marv.Plugins.IdleRpg.Services;

/// <summary>Production clock returning <see cref="DateTimeOffset.UtcNow"/>.</summary>
public sealed class SystemGameClock : IGameClock
{
    /// <inheritdoc />
    public long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
}
