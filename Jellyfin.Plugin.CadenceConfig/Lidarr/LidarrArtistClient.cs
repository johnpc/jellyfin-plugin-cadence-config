using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.CadenceConfig.Configuration;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.CadenceConfig.Lidarr
{
    /// <summary>
    /// Reads Lidarr's tracked-artist list (<c>GET /api/v1/artist</c>) with the API key attached
    /// server-side, so Discover can mark an artist as being added to Cadence. The key never leaves
    /// the Jellyfin process; the client gets names only. Unconfigured or failing Lidarr → null.
    /// </summary>
    public sealed class LidarrArtistClient : ILidarrArtists
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly Func<PluginConfiguration> _config;
        private readonly ILogger<LidarrArtistClient> _logger;

        /// <summary>Initializes a new instance of the <see cref="LidarrArtistClient"/> class.</summary>
        /// <param name="httpClientFactory">The Jellyfin-provided HTTP client factory.</param>
        /// <param name="config">Reads the current plugin configuration (Lidarr URL + key).</param>
        /// <param name="logger">The logger.</param>
        public LidarrArtistClient(IHttpClientFactory httpClientFactory, Func<PluginConfiguration> config, ILogger<LidarrArtistClient> logger)
        {
            _httpClientFactory = httpClientFactory;
            _config = config;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<string>?> TrackedArtistNamesAsync(CancellationToken cancellationToken)
        {
            var config = _config();
            if (!LidarrUpstream.IsValidBaseUrl(config.LidarrUrl) || string.IsNullOrWhiteSpace(config.LidarrApiKey))
            {
                return null;
            }

            var target = LidarrUpstream.Build(config.LidarrUrl, "artist")!;
            using var request = new HttpRequestMessage(HttpMethod.Get, target);
            request.Headers.TryAddWithoutValidation("X-Api-Key", config.LidarrApiKey);
            try
            {
                var client = _httpClientFactory.CreateClient("CadenceConfig");
                using var response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
                response.EnsureSuccessStatusCode();
                var artists = await response.Content.ReadFromJsonAsync<List<LidarrArtist>>(cancellationToken).ConfigureAwait(false);
                return artists?.Select(a => a.ArtistName).OfType<string>().ToList() ?? new List<string>();
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
            {
                _logger.LogWarning(ex, "CadenceConfig: could not read Lidarr's artist list from {Target}.", target);
                return null;
            }
        }
    }
}
