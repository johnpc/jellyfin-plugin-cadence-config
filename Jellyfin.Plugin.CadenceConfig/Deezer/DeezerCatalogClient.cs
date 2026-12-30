using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.CadenceConfig.Deezer
{
    /// <summary>
    /// Reads Deezer's public catalog (charts, editorial shelf, search, discographies) through the
    /// unauthenticated api.deezer.com for the Discover tab. No key, no secret. Every failure — network,
    /// bad JSON, or Deezer's HTTP-200 error envelope — is logged at Warning and answered as empty so a
    /// Discover section goes blank instead of the whole response failing.
    /// </summary>
    public sealed class DeezerCatalogClient : IDeezerCatalog
    {
        private const string ApiRoot = "https://api.deezer.com";

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly DeezerClient _playlists;
        private readonly ILogger<DeezerCatalogClient> _logger;

        /// <summary>Initializes a new instance of the <see cref="DeezerCatalogClient"/> class.</summary>
        /// <param name="httpClientFactory">The Jellyfin-provided HTTP client factory.</param>
        /// <param name="playlists">The playlist reader (paged track fetch).</param>
        /// <param name="logger">The logger.</param>
        public DeezerCatalogClient(IHttpClientFactory httpClientFactory, DeezerClient playlists, ILogger<DeezerCatalogClient> logger)
        {
            _httpClientFactory = httpClientFactory;
            _playlists = playlists;
            _logger = logger;
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<DeezerCatalogPlaylist>> SearchPlaylistsAsync(string query, CancellationToken cancellationToken) =>
            ListAsync<DeezerCatalogPlaylist>($"{ApiRoot}/search/playlist?q={Uri.EscapeDataString(query)}&limit=25", cancellationToken);

        /// <inheritdoc />
        public async Task<DeezerCatalogPlaylist?> PlaylistAsync(long id, CancellationToken cancellationToken)
        {
            var playlist = await GetAsync<DeezerCatalogPlaylist>($"{ApiRoot}/playlist/{id}", cancellationToken).ConfigureAwait(false);
            if (playlist?.Error != null)
            {
                _logger.LogWarning("Deezer playlist {Id} unavailable: {Msg}", id, playlist.Error.Message);
                return null;
            }

            return playlist is { Id: > 0 } ? playlist : null;
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<DeezerCatalogPlaylist>> ChartPlaylistsAsync(CancellationToken cancellationToken) =>
            ListAsync<DeezerCatalogPlaylist>($"{ApiRoot}/chart/0/playlists?limit=10", cancellationToken);

        /// <inheritdoc />
        public async Task<IReadOnlyList<DeezerCatalogPlaylist>> EditorialPlaylistsAsync(CancellationToken cancellationToken)
        {
            var charts = await GetAsync<DeezerEditorialCharts>($"{ApiRoot}/editorial/0/charts", cancellationToken).ConfigureAwait(false);
            if (charts?.Error != null)
            {
                _logger.LogWarning("Deezer editorial charts unavailable: {Msg}", charts.Error.Message);
            }

            return charts?.Playlists?.Data ?? Array.Empty<DeezerCatalogPlaylist>();
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<DeezerCatalogArtist>> ChartArtistsAsync(CancellationToken cancellationToken) =>
            ListAsync<DeezerCatalogArtist>($"{ApiRoot}/chart/0/artists?limit=20", cancellationToken);

        /// <inheritdoc />
        public Task<IReadOnlyList<DeezerCatalogAlbum>> ChartAlbumsAsync(CancellationToken cancellationToken) =>
            ListAsync<DeezerCatalogAlbum>($"{ApiRoot}/chart/0/albums?limit=20", cancellationToken);

        /// <inheritdoc />
        public async Task<DeezerCatalogArtist?> SearchArtistAsync(string name, CancellationToken cancellationToken)
        {
            var hits = await ListAsync<DeezerCatalogArtist>($"{ApiRoot}/search/artist?q={Uri.EscapeDataString(name)}&limit=1", cancellationToken).ConfigureAwait(false);
            return hits.Count > 0 ? hits[0] : null;
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<DeezerCatalogAlbum>> ArtistAlbumsAsync(long artistId, CancellationToken cancellationToken) =>
            ListAsync<DeezerCatalogAlbum>($"{ApiRoot}/artist/{artistId}/albums?limit=10", cancellationToken);

        /// <inheritdoc />
        public async Task<IReadOnlyList<DeezerTrack>?> PlaylistTracksAsync(string deezerId, CancellationToken cancellationToken)
        {
            var imported = await _playlists.FetchPlaylistAsync(deezerId, cancellationToken).ConfigureAwait(false);
            return imported?.Tracks;
        }

        private async Task<IReadOnlyList<T>> ListAsync<T>(string url, CancellationToken cancellationToken)
        {
            var list = await GetAsync<DeezerDataList<T>>(url, cancellationToken).ConfigureAwait(false);
            if (list?.Error != null)
            {
                _logger.LogWarning("Deezer request to {Url} rejected: {Msg}", url, list.Error.Message);
            }

            return list?.Data ?? Array.Empty<T>();
        }

        private async Task<T?> GetAsync<T>(string url, CancellationToken cancellationToken)
            where T : class
        {
            try
            {
                var client = _httpClientFactory.CreateClient("CadenceConfig");
                return await client.GetFromJsonAsync<T>(url, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
            {
                _logger.LogWarning(ex, "Deezer request to {Url} failed.", url);
                return null;
            }
        }
    }
}
