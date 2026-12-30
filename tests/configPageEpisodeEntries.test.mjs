import assert from 'node:assert/strict';
import test from 'node:test';
import { createEpisodeEntries, episodeNumbersInRange } from '../src/Jellyfin.Plugin.WatchOrder/Configuration/Web/configPage.js';

test('range selection creates one metadata-bearing entry for every selected episode number', () => {
    const numbers = episodeNumbersInRange(4, 6);
    const entries = createEpisodeEntries(
        { name: 'Show', year: 2001, providerIds: { Tvdb: 'series-id' } },
        2,
        numbers,
        [
            { number: 3, title: 'Not selected', providerIds: { Tvdb: 'episode-3' } },
            { number: 4, title: 'Selected four', year: 2001, providerIds: { Tvdb: 'episode-4' } },
            { number: 6, title: 'Selected six', year: 2001, providerIds: { Tmdb: 'episode-6' } },
            { number: 7, title: 'Not selected', providerIds: { Tvdb: 'episode-7' } }
        ]
    );

    assert.deepEqual(entries.map((entry) => entry.episode), [4, 5, 6]);
    assert.deepEqual(entries.map((entry) => entry.type), ['episode', 'episode', 'episode']);
    assert.equal(entries[0].episodeTitle, 'Selected four');
    assert.deepEqual(entries[0].episodeProviderIds, { Tvdb: 'episode-4' });
    assert.equal(entries[1].episodeTitle, undefined);
    assert.deepEqual(entries[1].providerIds, { Tvdb: 'series-id' });
    assert.equal(entries[2].episodeYear, 2001);
    assert.deepEqual(entries[2].episodeProviderIds, { Tmdb: 'episode-6' });
});

test('whole-season selection uses only the episode list returned for that season', () => {
    const episodesFromSelectedSeason = [
        { number: 1, title: 'One', providerIds: { Tvdb: 'episode-1' } },
        { number: 3, title: 'Three', providerIds: { Tvdb: 'episode-3' } }
    ];

    const entries = createEpisodeEntries(
        { name: 'Show', providerIds: { Tvdb: 'series-id' } },
        1,
        episodesFromSelectedSeason.map((episode) => episode.number),
        episodesFromSelectedSeason
    );

    assert.deepEqual(entries.map((entry) => entry.episode), [1, 3]);
    assert.deepEqual(entries.map((entry) => entry.episodeProviderIds), [{ Tvdb: 'episode-1' }, { Tvdb: 'episode-3' }]);
});