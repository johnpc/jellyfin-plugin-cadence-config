using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.CadenceConfig.Deezer;
using Jellyfin.Plugin.CadenceConfig.Metrics;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.CadenceConfig.Grab
{
    /// <summary>
    /// Asks Music Grabber for the tracks a Deezer playlist has that the library does not — as ONE
    /// verified bulk import per batch (see <see cref="BulkImportLines"/> for why not per-track picks).
    /// Fire-and-forget: the grabber downloads in its own time and the sync task folds landed files
    /// into the playlist on its next run.
    /// </summary>
    [ExcludeFromCodeCoverage]
    public sealed class GrabFulfillmentService
    {
        private readonly MusicGrabberClient _grabber;
        private readonly IMetrics _metrics;
        private readonly ILogger<GrabFulfillmentService> _logger;

        /// <summary>Initializes a new instance of the <see cref="GrabFulfillmentService"/> class.</summary>
        /// <param name="grabber">The Music Grabber client.</param>
        /// <param name="metrics">Where grabbed / failed tracks are counted.</param>
        /// <param name="logger">The logger.</param>
        public GrabFulfillmentService(MusicGrabberClient grabber, IMetrics metrics, ILogger<GrabFulfillmentService> logger)
        {
            _grabber = grabber;
            _metrics = metrics;
            _logger = logger;
        }

        /// <summary>Queue the missing tracks with the grabber.</summary>
        /// <param name="missing">Tracks not in the library.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>How many tracks the grabber accepted.</returns>
        public async Task<int> FulfillAsync(IReadOnlyList<DeezerTrack> missing, CancellationToken cancellationToken)
        {
            if (missing.Count == 0 || !_grabber.IsConfigured())
            {
                return 0;
            }

            var queued = await _grabber.QueueAsync(BulkImportRequest.For(missing), cancellationToken).ConfigureAwait(false);
            _metrics.Add(CadenceMetrics.DeezerSyncTracks, queued, "grabbed");
            _metrics.Add(CadenceMetrics.DeezerSyncTracks, Math.Max(0, missing.Count - queued), "grab_failed");
            _logger.LogInformation("Grab fulfillment: {Queued} of {Total} missing track(s) queued for verified download.", queued, missing.Count);
            return queued;
        }
    }
}
