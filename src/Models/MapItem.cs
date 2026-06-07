namespace Marv.Plugins.IdleRpg.Models;

/// <summary>
/// An item dropped on the map that can be picked up by players who walk over it.
/// Items degrade over time and are eventually removed.
/// </summary>
public sealed class MapItem
{
    /// <summary>The equipment slot type of this item.</summary>
    public required ItemSlot Type { get; set; }

    /// <summary>The item's level (and optional unique tag).</summary>
    public ItemLevel Level { get; set; }

    /// <summary>
    /// Unix timestamp of the last time this item was processed for degradation.
    /// </summary>
    public long LastTime { get; set; }
}
