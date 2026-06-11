namespace Marv.Plugins.IdleRpg.Services;

/// <summary>Provides the current time as a Unix timestamp.</summary>
public interface IGameClock
{
    /// <summary>Gets the current Unix timestamp in seconds.</summary>
    long Now { get; }
}
