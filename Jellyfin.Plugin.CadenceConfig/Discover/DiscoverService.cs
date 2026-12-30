using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.CadenceConfig.Deezer;
using Jellyfin.Plugin.CadenceConfig.Lidarr;
using Jellyfin.Plugin.CadenceConfig.Metrics;

namespace Jellyfin.Plugin.CadenceConfig.Discover
{
    /// <summary>
    /// Assembles the Discover tab's answers: Deezer's shelves and search, decorated with what Cadence
    /// has (<see cref="IDiscoverLibrary"/>) and what Lidarr is fetching (<see cref="ILidarrArtists"/>).
    /// A Deezer failure leaves a section empty, never the response failing. New releases are kept per
    /// caller for <see cref="NewReleasesTtl"/>.
    /// </summary>
    public sealed class DiscoverService
    {
        /// <summary>How long a caller's new releases are reused.</summary>
        public static readonly TimeSpan NewReleasesTtl = TimeSpan.FromHours(6);

        private readonly IDeezerCatalog _deezer;
        private readonly ILidarrArtists _lidarr;
        private readonly IDiscoverLibrary _library;
        private readonly Func<DateTimeOffset> _now;
        private readonly IMetrics _metrics;
        private readonly CallerCache<NewReleasesResult> _newReleases;

        /// <summary>Initializes a new instance of the <see cref="DiscoverService"/> class.</summary>
        /// <param name="deezer">Deezer's public catalog.</param>
        /// <param name="lidarr">Lidarr's tracked artists.</param>
        /// <param name="library">The Jellyfin side.</param>
        /// <param name="now">The clock.</param>
        /// <param name="metrics">Where the tracked-artist count is reported.</param>
        public DiscoverService(IDeezerCatalog deezer, ILidarrArtists lidarr, IDiscoverLibrary library, Func<DateTimeOffset> now, IMetrics metrics)
        {
            _deezer = deezer;
            _lidarr = lidarr;
            _library = library;
            _now = now;
            _metrics = metrics;
            _newReleases = new CallerCache<NewReleasesResult>(NewReleasesTtl, now);
        }

        /// <summary>One Deezer playlist's card by id — for a cold deep link to its Discover page. Null when Deezer has no such public playlist or the id is malformed.</summary>
        /// <param name="caller">The caller.</param>
        /// <param name="deezerId">Deezer's playlist id as the client sent it.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The card, or null.</returns>
        public async Task<DiscoverPlaylist?> PlaylistAsync(Guid caller, string? deezerId, CancellationToken cancellationToken)
        {
            if (!long.TryParse(deezerId, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var id))
            {
                return null;
            }

            var playlist = await _deezer.PlaylistAsync(id, cancellationToken).ConfigureAwait(false);
            return playlist == null
                ? null
                : DiscoverPlaylistMapper.Map(playlist, _library.FollowedPlaylistId(caller, id.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        }

        /// <summary>The playlist shelf (no query) or search hits (query), marked with what the caller follows.</summary>
        /// <param name="caller">The caller.</param>
        /// <param name="query">The search text, or blank for the shelf.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The playlists.</returns>
        public async Task<DiscoverPlaylistsResult> PlaylistsAsync(Guid caller, string? query, CancellationToken cancellationToken)
        {
            IReadOnlyList<DeezerCatalogPlaylist> playlists;
            if (string.IsNullOrWhiteSpace(query))
            {
                var chart = await _deezer.ChartPlaylistsAsync(cancellationToken).ConfigureAwait(false);
                var editorial = await _deezer.EditorialPlaylistsAsync(cancellationToken).ConfigureAwait(false);
                playlists = DiscoverPlaylistMapper.Shelf(chart, editorial);
            }
            else
            {
                playlists = await _deezer.SearchPlaylistsAsync(query.Trim(), cancellationToken).ConfigureAwait(false);
            }

            return new DiscoverPlaylistsResult
            {
                Items = playlists
                    .Select(p => DiscoverPlaylistMapper.Map(p, _library.FollowedPlaylistId(caller, p.Id.ToString(System.Globalization.CultureInfo.InvariantCulture))))
                    .ToList(),
            };
        }

        /// <summary>How much of a Deezer playlist Cadence has; an unreadable playlist reports nothing known.</summary>
        /// <param name="deezerId">Deezer's playlist id.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The coverage.</returns>
        public async Task<PlaylistCoverage> CoverageAsync(string deezerId, CancellationToken cancellationToken)
        {
            var tracks = await _deezer.PlaylistTracksAsync(deezerId, cancellationToken).ConfigureAwait(false);
            return tracks == null
                ? PlaylistCoverageBuilder.Unknown(deezerId)
                : PlaylistCoverageBuilder.Build(deezerId, tracks, _library.TrackIndex());
        }

        /// <summary>Deezer's charted artists and albums, decorated.</summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The trending result.</returns>
        public async Task<TrendingResult> TrendingAsync(CancellationToken cancellationToken)
        {
            var artists = await _deezer.ChartArtistsAsync(cancellationToken).ConfigureAwait(false);
            var albums = await _deezer.ChartAlbumsAsync(cancellationToken).ConfigureAwait(false);
            var lidarr = await LidarrIndexAsync(cancellationToken).ConfigureAwait(false);
            var catalog = _library.Catalog();
            return new TrendingResult
            {
                Artists = artists.Select(a => DiscoverDecorator.Artist(a, catalog, lidarr)).ToList(),
                Albums = albums.Select(a => DiscoverDecorator.Album(a, null, catalog, lidarr)).ToList(),
            };
        }

        /// <summary>Recent releases from the caller's favorite artists, cached per caller.</summary>
        /// <param name="caller">The caller.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The new releases.</returns>
        public async Task<NewReleasesResult> NewReleasesAsync(Guid caller, CancellationToken cancellationToken)
        {
            var cached = _newReleases.Fresh(caller);
            if (cached != null)
            {
                return cached;
            }

            var names = FavoriteArtistPicker.Pick(_library.FavoriteArtistNames(caller));
            var today = DateOnly.FromDateTime(_now().UtcDateTime);
            var recent = new List<(DeezerCatalogAlbum Album, string Artist)>();
            foreach (var name in names)
            {
                var artist = await _deezer.SearchArtistAsync(name, cancellationToken).ConfigureAwait(false);
                if (artist == null)
                {
                    continue;
                }

                var albums = await _deezer.ArtistAlbumsAsync(artist.Id, cancellationToken).ConfigureAwait(false);
                recent.AddRange(ReleaseWindow.Recent(albums, today).Select(a => (a, artist.Name ?? name)));
            }

            var lidarr = await LidarrIndexAsync(cancellationToken).ConfigureAwait(false);
            var catalog = _library.Catalog();
            var result = new NewReleasesResult
            {
                Albums = ReleaseWindow.NewestFirst(recent.Select(r => DiscoverDecorator.Album(r.Album, r.Artist, catalog, lidarr))),
                FollowedArtists = names.Count,
            };
            _newReleases.Put(caller, result);
            return result;
        }

        /// <summary>Lidarr's tracked artists, indexed; the count is reported as a gauge whenever Lidarr answered.</summary>
        private async Task<LidarrArtistIndex> LidarrIndexAsync(CancellationToken cancellationToken)
        {
            var names = await _lidarr.TrackedArtistNamesAsync(cancellationToken).ConfigureAwait(false);
            if (names != null)
            {
                _metrics.SetGauge(CadenceMetrics.LidarrTrackedArtists, names.Count);
            }

            return LidarrArtistIndex.From(names);
        }
    }
}
