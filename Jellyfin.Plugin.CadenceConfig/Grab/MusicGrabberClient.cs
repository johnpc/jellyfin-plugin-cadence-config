using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.CadenceConfig.Grab
{
    /// <summary>
    /// The Music Grabber API, reduced to the one call that gets verified results: a bulk import of
    /// "Artist - Title" lines. The grabber then searches every enabled source itself, insists the
    /// download proves it is the requested artist and version (AcoustID fingerprint, MusicBrainz
    /// duration, source metadata), trashes and lists anything it cannot confirm under Mismatches,
    /// and tags + files what passes. This client never picks a search result: a hand-picked result
    /// is trusted as-is by the grabber, which let wrong versions through.
    /// </summary>
    [ExcludeFromCodeCoverage]
    public sealed class MusicGrabberClient
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<MusicGrabberClient> _logger;

        /// <summary>Initializes a new instance of the <see cref="MusicGrabberClient"/> class.</summary>
        /// <param name="httpClientFactory">The HTTP client factory.</param>
        /// <param name="logger">The logger.</param>
        public MusicGrabberClient(IHttpClientFactory httpClientFactory, ILogger<MusicGrabberClient> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        /// <summary>Whether a grabber URL and API key are configured.</summary>
        /// <returns>True when both are set.</returns>
        public bool IsConfigured()
        {
            var cfg = Plugin.GetConfiguration();
            return !string.IsNullOrWhiteSpace(cfg.MusicGrabberUrl) && !string.IsNullOrWhiteSpace(cfg.MusicGrabberApiKey);
        }

        /// <summary>Queue one bulk import of the given lines; the grabber works through it on its own.</summary>
        /// <param name="lines">"Artist - Title" lines (<see cref="BulkImportLines"/>).</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>How many tracks the grabber accepted, or 0 when the call failed.</returns>
        public async Task<int> QueueAsync(IReadOnlyList<string> lines, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(lines);
            if (lines.Count == 0)
            {
                return 0;
            }

            try
            {
                var cfg = Plugin.GetConfiguration();
                var client = _httpClientFactory.CreateClient("CadenceConfig");
                using var req = new HttpRequestMessage(HttpMethod.Post, cfg.MusicGrabberUrl.TrimEnd('/') + "/api/bulk-import-async")
                {
                    Content = JsonContent.Create(new { songs = string.Join("\n", lines), create_playlist = false, preferred_sources = "all" }),
                };
                req.Headers.Add("X-API-Key", cfg.MusicGrabberApiKey);
                using var res = await client.SendAsync(req, cancellationToken).ConfigureAwait(false);
                if (!res.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Music Grabber: bulk import of {Count} line(s) → HTTP {Code}.", lines.Count, (int)res.StatusCode);
                    return 0;
                }

                var body = await res.Content.ReadFromJsonAsync<BulkImportResponse>(cancellationToken).ConfigureAwait(false);
                _logger.LogInformation("Music Grabber: bulk import {Id} queued {Accepted} of {Count} track(s).", body?.ImportId, body?.TotalTracks ?? 0, lines.Count);
                return body?.TotalTracks ?? 0;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Music Grabber: bulk import of {Count} line(s) failed.", lines.Count);
                return 0;
            }
        }
    }
}
