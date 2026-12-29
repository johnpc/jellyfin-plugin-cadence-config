using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.CadenceConfig.Covers;
using Jellyfin.Plugin.CadenceConfig.Deezer;
using Jellyfin.Plugin.CadenceConfig.Grab;
using Jellyfin.Plugin.CadenceConfig.Metrics;
using MediaBrowser.Controller.Library;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.CadenceConfig.Sync
{
    /// <summary>
    /// The shared engine behind the one-shot Deezer import and the scheduled re-sync: read a public
    /// Deezer or Apple Music playlist, match against the user's library, create/top-up the Jellyfin playlist
    /// (<see cref="PlaylistWriter"/>), cover it, and grab the missing tracks. Set math is the pure
    /// <see cref="PlaylistSync"/>/<see cref="DeezerMatcher"/>; this is the live-Jellyfin plumbing, so it's excluded from coverage.
    /// </summary>
    [ExcludeFromCodeCoverage]
    public sealed class DeezerImportService
    {
        private readonly PlaylistSource _source;
        private readonly ILibraryManager _libraryManager;
        private readonly PlaylistWriter _playlists;
        private readonly GrabFulfillmentService _grabFulfillment;
        private readonly PlaylistCoverService _coverService;
        private readonly IMetrics _metrics;
        private readonly ILogger<DeezerImportService> _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="DeezerImportService"/> class.
        /// </summary>
        /// <param name="source">Reads the Deezer or Apple Music playlist.</param>
        /// <param name="libraryManager">Jellyfin library manager (to index audio items).</param>
        /// <param name="playlists">Creates, fills and publishes the mirrored Jellyfin playlists.</param>
        /// <param name="grabFulfillment">Fetches missing tracks via Music Grabber + tags them.</param>
        /// <param name="coverService">Generates the imported playlist's cover.</param>
        /// <param name="metrics">Where imports and sync results are counted.</param>
        /// <param name="logger">The logger.</param>
        public DeezerImportService(
            PlaylistSource source,
            ILibraryManager libraryManager,
            PlaylistWriter playlists,
            GrabFulfillmentService grabFulfillment,
            PlaylistCoverService coverService,
            IMetrics metrics,
            ILogger<DeezerImportService> logger)
        {
            _source = source;
            _libraryManager = libraryManager;
            _playlists = playlists;
            _grabFulfillment = grabFulfillment;
            _coverService = coverService;
            _metrics = metrics;
            _logger = logger;
        }

        /// <summary>
        /// Imports a Deezer playlist for a user: matches, creates or reuses the Jellyfin playlist,
        /// additively adds newly-owned tracks, and records a subscription so the task keeps it fresh.
        /// </summary>
        /// <param name="userId">The owning user id.</param>
        /// <param name="url">A Deezer or Apple Music playlist URL or bare id.</param>
        /// <param name="isPublic">When true, mark the playlist public so it appears in the shared/community view.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The import result, or null when the Deezer playlist could not be read.</returns>
        public async Task<DeezerImportResult?> ImportAsync(Guid userId, string? url, bool isPublic, CancellationToken cancellationToken)
        {
            var imported = await _source.FetchPlaylistAsync(url, cancellationToken).ConfigureAwait(false);
            _metrics.Increment(CadenceMetrics.DeezerImports, MetricLabels.Lower(PlaylistSource.ServiceOf(url)), imported == null ? "error" : "ok");
            if (imported == null)
            {
                return null;
            }

            var deezerId = PlaylistSource.ParseId(url) ?? string.Empty;
            var match = DeezerMatcher.Match(imported.Tracks, BuildLibraryIndex(userId));

            var existing = DeezerSubscriptionStore.Find(userId, deezerId);
            var playlistId = await _playlists.ResolveAsync(existing, imported.Title, userId).ConfigureAwait(false);
            var added = await _playlists.AddNewTracksAsync(playlistId, userId, match.FoundItemIds).ConfigureAwait(false);
            if (isPublic)
            {
                await _playlists.MakePublicAsync(playlistId, cancellationToken).ConfigureAwait(false);
            }

            DeezerSubscriptionStore.Save(userId, deezerId, playlistId, match.MissingArtists, NewTracks.Ids(imported.Tracks));
            await CoverAndGrabAsync(playlistId, match.MissingTracks, cancellationToken).ConfigureAwait(false);

            _logger.LogInformation(
                "Deezer import '{Name}': {Matched}/{Total} matched, {Added} newly added, {Missing} artists missing, {MissingTracks} tracks queued to grab.",
                imported.Title,
                match.FoundCount,
                imported.Tracks.Count,
                added,
                match.MissingArtistCount,
                match.MissingTracks.Count);

            return new DeezerImportResult
            {
                PlaylistId = playlistId,
                PlaylistName = imported.Title,
                AddedCount = match.FoundCount,
                TotalCount = imported.Tracks.Count,
                MissingArtists = match.MissingArtists,
            };
        }

        /// <summary>
        /// Re-syncs one existing subscription: re-matches against the (possibly grown) library and
        /// additively adds any newly-owned tracks to the already-created Jellyfin playlist.
        /// </summary>
        /// <param name="subscription">The subscription to refresh.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>Tracks newly added, plus missing tracks new to the Deezer list (batched by the caller).</returns>
        public async Task<SyncOutcome> SyncSubscriptionAsync(DeezerSubscription subscription, CancellationToken cancellationToken)
        {
            var imported = await _source.FetchPlaylistAsync(subscription.DeezerPlaylistId, cancellationToken).ConfigureAwait(false);
            if (imported == null)
            {
                _logger.LogWarning("Deezer subscription {Id} unavailable this run; skipping.", subscription.DeezerPlaylistId);
                return SyncOutcome.Nothing;
            }

            var match = DeezerMatcher.Match(imported.Tracks, BuildLibraryIndex(subscription.UserId));
            _metrics.Add(CadenceMetrics.DeezerSyncTracks, match.FoundCount, "matched");
            _metrics.Add(CadenceMetrics.DeezerSyncTracks, match.MissingTracks.Count, "missing");
            var added = await _playlists.AddNewTracksAsync(subscription.JellyfinPlaylistId, subscription.UserId, match.FoundItemIds).ConfigureAwait(false);
            var fresh = NewTracks.Since(subscription.KnownTrackIds, match.MissingTracks);
            DeezerSubscriptionStore.Save(subscription.UserId, subscription.DeezerPlaylistId, subscription.JellyfinPlaylistId, match.MissingArtists, NewTracks.Ids(imported.Tracks));

            _logger.LogInformation(
                "Deezer sync '{Name}': {Added} newly added ({Matched}/{Total} now owned, {Missing} artists missing, {Fresh} new missing track(s) queued to grab).",
                imported.Title,
                added,
                match.FoundCount,
                imported.Tracks.Count,
                match.MissingArtistCount,
                fresh.Count);

            return new SyncOutcome(added, fresh);
        }

        /// <summary>Queue ONE grabber import for a whole run's new missing tracks.</summary>
        /// <param name="tracks">Missing tracks new to their playlists, across every subscription.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>How many the grabber accepted.</returns>
        public Task<int> GrabAsync(IReadOnlyList<DeezerTrack> tracks, CancellationToken cancellationToken) =>
            _grabFulfillment.FulfillAsync(tracks, cancellationToken);

        /// <summary>
        /// The current missing artists for a mirrored playlist, recomputed against the user's library (an
        /// artist Lidarr filled in drops off at once); falls back to the persisted list when Deezer is
        /// unreachable. Null when no subscription mirrors that Jellyfin playlist.
        /// </summary>
        /// <param name="userId">The calling user id (must own the subscription).</param>
        /// <param name="jellyfinPlaylistId">The Jellyfin playlist id shown on the client.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The Deezer playlist id + current missing artists, or null when not a subscription.</returns>
        public async Task<DeezerSubscriptionStatus?> GetMissingArtistsAsync(Guid userId, string jellyfinPlaylistId, CancellationToken cancellationToken)
        {
            var sub = Array.Find(
                Plugin.GetConfiguration().DeezerSubscriptions,
                s => s.UserId == userId && string.Equals(s.JellyfinPlaylistId, jellyfinPlaylistId, StringComparison.Ordinal));
            if (sub == null)
            {
                return null;
            }

            var imported = await _source.FetchPlaylistAsync(sub.DeezerPlaylistId, cancellationToken).ConfigureAwait(false);
            if (imported == null)
            {
                // Deezer unreachable — return the last-known persisted list rather than nothing.
                return new DeezerSubscriptionStatus(sub.DeezerPlaylistId, sub.MissingArtists);
            }

            var match = DeezerMatcher.Match(imported.Tracks, BuildLibraryIndex(userId));
            DeezerSubscriptionStore.Save(userId, sub.DeezerPlaylistId, sub.JellyfinPlaylistId, match.MissingArtists);
            return new DeezerSubscriptionStatus(sub.DeezerPlaylistId, match.MissingArtists);
        }

        private Dictionary<TrackKey, string> BuildLibraryIndex(Guid userId) =>
            LibraryIndex.Build(_libraryManager, userId);

        private async Task CoverAndGrabAsync(string playlistId, IReadOnlyList<DeezerTrack> missing, CancellationToken cancellationToken)
        {
            if (Guid.TryParse(playlistId, out var pid))
            {
                await _coverService.CoverPlaylistAsync(pid, cancellationToken).ConfigureAwait(false);
            }

            _ = Task.Run(() => _grabFulfillment.FulfillAsync(missing, CancellationToken.None));
        }
    }
}
