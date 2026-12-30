using Jellyfin.Plugin.WatchOrder.Services;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.Providers;
using Xunit;

namespace Jellyfin.Plugin.WatchOrder.Tests;

public sealed class EpisodeMetadataLookupTests
{
    [Fact]
    public async Task GetRange_QueriesEveryNumberAndKeepsMissingEpisodesAsDiscretePositions()
    {
        var requests = new List<int>();
        var provider = ProgressBatchTests.FakeOf<IProviderManager>((method, args) =>
        {
            Assert.Equal("GetRemoteSearchResults", method);
            var query = (RemoteSearchQuery<EpisodeInfo>)args[0]!;
            var info = query.SearchInfo;
            requests.Add(info.IndexNumber!.Value);
            Assert.Equal(2, info.ParentIndexNumber);
            Assert.Equal("TheTVDB", query.SearchProviderName);
            Assert.Equal("series-id", info.SeriesProviderIds["Tvdb"]);

            var results = info.IndexNumber == 3
                ? Array.Empty<RemoteSearchResult>()
                : new[]
                {
                    new RemoteSearchResult
                    {
                        IndexNumber = info.IndexNumber,
                        ParentIndexNumber = info.ParentIndexNumber,
                        Name = $"Episode {info.IndexNumber}",
                        ProductionYear = 2024,
                        ProviderIds = new Dictionary<string, string> { ["Tvdb"] = $"episode-{info.IndexNumber}" }
                    }
                };
            return Task.FromResult<IEnumerable<RemoteSearchResult>>(results);
        });
        var lookup = new EpisodeMetadataLookup(provider);

        var episodes = await lookup.GetRange("Show", new Dictionary<string, string> { ["Tvdb"] = "series-id" }, "TheTVDB", 2, 2, 4, CancellationToken.None);

        Assert.Equal(new[] { 2, 3, 4 }, requests);
        Assert.Equal(new[] { 2, 3, 4 }, episodes.Select(episode => episode.Episode));
        Assert.Equal("episode-2", episodes[0].ProviderIds["Tvdb"]);
        Assert.Empty(episodes[1].ProviderIds);
        Assert.Equal("Episode 4", episodes[2].Title);
    }

    [Fact]
    public async Task GetRange_RejectsMoreThanTheConfiguredEpisodeLimit()
    {
        var provider = ProgressBatchTests.FakeOf<IProviderManager>((_, _) => throw new InvalidOperationException("Provider should not be queried."));
        var lookup = new EpisodeMetadataLookup(provider);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => lookup.GetRange(
            "Show",
            new Dictionary<string, string> { ["Tvdb"] = "series-id" },
            "TheTVDB",
            1,
            0,
            EpisodeMetadataLookup.MaxEpisodesPerLookup,
            CancellationToken.None));
    }

    [Fact]
    public async Task GetSeason_UsesMetadataEpisodesAndStopsAfterConsecutiveEndOfSeasonMisses()
    {
        var requests = new List<int>();
        var provider = ProgressBatchTests.FakeOf<IProviderManager>((_, args) =>
        {
            var query = (RemoteSearchQuery<EpisodeInfo>)args[0]!;
            var info = query.SearchInfo;
            var number = info.IndexNumber!.Value;
            requests.Add(number);
            var found = number is 0 or 1 or 3;
            IEnumerable<RemoteSearchResult> results = found
                ? new[]
                {
                    new RemoteSearchResult
                    {
                        IndexNumber = number,
                        ParentIndexNumber = info.ParentIndexNumber,
                        Name = $"Episode {number}",
                        ProviderIds = new Dictionary<string, string> { ["Tmdb"] = $"episode-{number}" }
                    }
                }
                : Array.Empty<RemoteSearchResult>();
            return Task.FromResult(results);
        });
        var lookup = new EpisodeMetadataLookup(provider);

        var episodes = await lookup.GetSeason("Show", new Dictionary<string, string> { ["Tmdb"] = "series-id" }, "TMDb", 1, CancellationToken.None);

        Assert.Equal(new[] { 0, 1, 3 }, episodes.Select(episode => episode.Episode));
        Assert.Equal(Enumerable.Range(0, 7), requests);
        Assert.Equal("episode-3", episodes[^1].ProviderIds["Tmdb"]);
    }

    [Fact]
    public async Task GetSeason_StopsAfterThreeMissesWhenProviderFindsNoEpisodes()
    {
        var requests = new List<int>();
        var provider = ProgressBatchTests.FakeOf<IProviderManager>((_, args) =>
        {
            var query = (RemoteSearchQuery<EpisodeInfo>)args[0]!;
            requests.Add(query.SearchInfo.IndexNumber!.Value);
            return Task.FromResult<IEnumerable<RemoteSearchResult>>(Array.Empty<RemoteSearchResult>());
        });
        var lookup = new EpisodeMetadataLookup(provider);

        var episodes = await lookup.GetSeason("Show", new Dictionary<string, string> { ["Tvdb"] = "series-id" }, "TheTVDB", 1, CancellationToken.None);

        Assert.Empty(episodes);
        Assert.Equal(new[] { 0, 1, 2 }, requests);
    }

    [Fact]
    public async Task GetSeason_DoesNotReturnMoreThanTheConfiguredEpisodeLimit()
    {
        var requests = new List<int>();
        var provider = ProgressBatchTests.FakeOf<IProviderManager>((_, args) =>
        {
            var query = (RemoteSearchQuery<EpisodeInfo>)args[0]!;
            var number = query.SearchInfo.IndexNumber!.Value;
            requests.Add(number);
            return Task.FromResult<IEnumerable<RemoteSearchResult>>(
                new[] { new RemoteSearchResult { IndexNumber = number, ParentIndexNumber = 1 } });
        });
        var lookup = new EpisodeMetadataLookup(provider);

        var episodes = await lookup.GetSeason("Show", new Dictionary<string, string> { ["Tvdb"] = "series-id" }, "TheTVDB", 1, CancellationToken.None);

        Assert.Equal(EpisodeMetadataLookup.MaxEpisodesPerLookup, episodes.Count);
        Assert.Equal(Enumerable.Range(0, EpisodeMetadataLookup.MaxEpisodesPerLookup), requests);
    }
}
