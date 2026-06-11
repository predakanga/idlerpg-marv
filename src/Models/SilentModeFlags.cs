namespace Marv.Plugins.IdleRpg.Models;

/// <summary>Controls which categories of IRC output are suppressed.</summary>
[Flags]
public enum SilentModeFlags
{
    /// <summary>No output suppressed.</summary>
    None = 0,

    /// <summary>Suppress channel messages.</summary>
    Channel = 1,

    /// <summary>Suppress private messages and notices.</summary>
    Private = 2,

    /// <summary>Suppress all output.</summary>
    All = Channel | Private,
}
