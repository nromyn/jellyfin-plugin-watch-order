namespace Jellyfin.Plugin.WatchOrder.Models;

/// <summary>Result of explicitly expanding entries and adding episode provider ids to a draft.</summary>
public sealed class EpisodeMetadataUpdateResult
{
    /// <summary>Gets or sets the updated draft. It is not saved until the user saves it.</summary>
    public WatchOrderDefinition Definition { get; set; } = new();

    /// <summary>Gets or sets the number of entries that received episode provider ids.</summary>
    public int EpisodeIdsAdded { get; set; }

    /// <summary>Gets or sets warnings for entries whose episode metadata could not be resolved.</summary>
    public IReadOnlyList<string> Warnings { get; set; } = Array.Empty<string>();
}
