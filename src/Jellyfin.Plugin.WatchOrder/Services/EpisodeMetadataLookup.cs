using Jellyfin.Plugin.WatchOrder.Models;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.Providers;

namespace Jellyfin.Plugin.WatchOrder.Services;

/// <summary>Looks up discrete episode metadata through Jellyfin's configured metadata providers.</summary>
public sealed class EpisodeMetadataLookup
{
    public const int MaxEpisodesPerLookup = 100;
    private const int ConsecutiveMissesToEndSeason = 3;

    private readonly IProviderManager _providerManager;

    /// <summary>Initializes a new instance of the <see cref="EpisodeMetadataLookup"/> class.</summary>
    /// <param name="providerManager">Jellyfin's metadata provider manager.</param>
    public EpisodeMetadataLookup(IProviderManager providerManager)
    {
        _providerManager = providerManager;
    }

    /// <summary>Looks up every episode number in an explicit, inclusive range.</summary>
    public async Task<IReadOnlyList<EpisodeMetadata>> GetRange(
        string? seriesName,
        IReadOnlyDictionary<string, string> seriesProviderIds,
        string? searchProviderName,
        int season,
        int from,
        int to,
        CancellationToken cancellationToken)
    {
        if (from < 0 || to < from || to - from + 1 > MaxEpisodesPerLookup)
        {
            throw new ArgumentOutOfRangeException(nameof(from), $"The episode range must be ordered and no longer than {MaxEpisodesPerLookup} episodes.");
        }

        var metadata = new List<EpisodeMetadata>(to - from + 1);
        for (var number = from; number <= to; number++)
        {
            var result = await SearchEpisode(seriesName, seriesProviderIds, searchProviderName, season, number, cancellationToken).ConfigureAwait(false);
            metadata.Add(ToMetadata(number, result));
        }

        return metadata;
    }

    /// <summary>Looks up episodes in a season until the metadata provider reports the season has ended.</summary>
    public async Task<IReadOnlyList<EpisodeMetadata>> GetSeason(
        string? seriesName,
        IReadOnlyDictionary<string, string> seriesProviderIds,
        string? searchProviderName,
        int season,
        CancellationToken cancellationToken)
    {
        var metadata = new List<EpisodeMetadata>();
        var misses = 0;
        for (var number = 0; number <= MaxEpisodesPerLookup; number++)
        {
            var result = await SearchEpisode(seriesName, seriesProviderIds, searchProviderName, season, number, cancellationToken).ConfigureAwait(false);
            if (result is null)
            {
                if (++misses >= ConsecutiveMissesToEndSeason)
                {
                    break;
                }

                continue;
            }

            misses = 0;
            metadata.Add(ToMetadata(number, result));
            if (metadata.Count == MaxEpisodesPerLookup)
            {
                break;
            }
        }

        return metadata;
    }

    private async Task<RemoteSearchResult?> SearchEpisode(
        string? seriesName,
        IReadOnlyDictionary<string, string> seriesProviderIds,
        string? searchProviderName,
        int season,
        int episode,
        CancellationToken cancellationToken)
    {
        var query = new RemoteSearchQuery<EpisodeInfo>
        {
            SearchProviderName = searchProviderName,
            IncludeDisabledProviders = false,
            SearchInfo = new EpisodeInfo
            {
                Name = seriesName ?? string.Empty,
                ParentIndexNumber = season,
                IndexNumber = episode,
                SeriesProviderIds = seriesProviderIds.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.OrdinalIgnoreCase)
            }
        };
        var results = await _providerManager.GetRemoteSearchResults<Episode, EpisodeInfo>(query, cancellationToken).ConfigureAwait(false);
        return results.FirstOrDefault(result =>
            result.IndexNumber == episode &&
            (result.ParentIndexNumber is null || result.ParentIndexNumber == season));
    }

    private static EpisodeMetadata ToMetadata(int number, RemoteSearchResult? result)
        => new(number, result?.Name, result?.ProductionYear, result?.ProviderIds ?? new Dictionary<string, string>());
}
