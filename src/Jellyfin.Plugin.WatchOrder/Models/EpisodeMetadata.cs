namespace Jellyfin.Plugin.WatchOrder.Models;

/// <summary>One episode returned by a metadata-provider lookup.</summary>
public sealed record EpisodeMetadata(
    int Episode,
    string? Title,
    int? Year,
    IReadOnlyDictionary<string, string> ProviderIds);

/// <summary>Episode metadata lookup requested by the order builder.</summary>
public sealed class EpisodeMetadataLookupRequest
{
    /// <summary>Gets or sets the series provider ids.</summary>
    public Dictionary<string, string> SeriesProviderIds { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Gets or sets the series name.</summary>
    public string? SeriesName { get; set; }

    /// <summary>Gets or sets the metadata provider selected for the series, if any.</summary>
    public string? SearchProviderName { get; set; }

    /// <summary>Gets or sets the season number.</summary>
    public int Season { get; set; }

    /// <summary>Gets or sets the first episode in an explicit range.</summary>
    public int? From { get; set; }

    /// <summary>Gets or sets the last episode in an explicit range.</summary>
    public int? To { get; set; }

    /// <summary>Gets or sets whether to retrieve the whole season.</summary>
    public bool WholeSeason { get; set; }
}
