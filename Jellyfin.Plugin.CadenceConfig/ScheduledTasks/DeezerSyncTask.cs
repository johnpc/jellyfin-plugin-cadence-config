using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.CadenceConfig.Deezer;
using Jellyfin.Plugin.CadenceConfig.Metrics;
using Jellyfin.Plugin.CadenceConfig.Sync;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Playlists;
using MediaBrowser.Model.Tasks;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.CadenceConfig.ScheduledTasks
{
    /// <summary>
    /// Keeps every mirrored Jellyfin playlist in step with its source Deezer playlist. On each run it
    /// re-matches each saved subscription against the user's current library and additively adds any
    /// newly-owned tracks — so once Lidarr fills in a previously-missing artist, the next run drops
    /// that track into the playlist. Additive only: it never removes tracks. A thin orchestrator that
    /// delegates the real work to <see cref="DeezerImportService"/>. Each subscription is triaged
    /// first (<see cref="SubscriptionTriage"/>) and synced on its own: a subscription whose owner was
    /// deleted is pruned, one whose playlist is gone is skipped, and any failure is logged and the
    /// run moves on — one bad subscription never stalls everyone else's playlists again.
    /// </summary>
    [ExcludeFromCodeCoverage]
    public sealed class DeezerSyncTask : IScheduledTask
    {
        private readonly DeezerImportService _importService;
        private readonly IUserManager _userManager;
        private readonly ILibraryManager _libraryManager;
        private readonly UntaggedRepair _repair;
        private readonly IMetrics _metrics;
        private readonly ILogger<DeezerSyncTask> _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="DeezerSyncTask"/> class.
        /// </summary>
        /// <param name="importService">The shared Deezer import/sync engine.</param>
        /// <param name="userManager">Resolves whether a subscription's owner still exists.</param>
        /// <param name="libraryManager">Resolves whether a mirrored playlist still exists.</param>
        /// <param name="repair">Re-reads half-indexed recent tracks before matching.</param>
        /// <param name="metrics">Where runs and subscription fates are reported.</param>
        /// <param name="logger">The logger.</param>
        public DeezerSyncTask(
            DeezerImportService importService,
            IUserManager userManager,
            ILibraryManager libraryManager,
            UntaggedRepair repair,
            IMetrics metrics,
            ILogger<DeezerSyncTask> logger)
        {
            _importService = importService;
            _userManager = userManager;
            _libraryManager = libraryManager;
            _repair = repair;
            _metrics = metrics;
            _logger = logger;
        }

        /// <inheritdoc />
        public string Name => "Sync Imported Playlists";

        /// <inheritdoc />
        public string Key => "CadenceConfigDeezerSync";

        /// <inheritdoc />
        public string Description =>
            "Adds newly-available library tracks to each Jellyfin playlist imported from Deezer or Apple Music, keeping it in sync as the library grows.";

        /// <inheritdoc />
        public string Category => "Library";

        /// <inheritdoc />
        public IEnumerable<TaskTriggerInfo> GetDefaultTriggers()
        {
            var hours = Plugin.GetConfiguration().SyncIntervalHours;
            if (hours <= 0)
            {
                hours = 12;
            }

            return new[]
            {
                new TaskTriggerInfo
                {
                    Type = TaskTriggerInfoType.IntervalTrigger,
                    IntervalTicks = TimeSpan.FromHours(hours).Ticks,
                },
            };
        }

        /// <inheritdoc />
        public Task ExecuteAsync(IProgress<double> progress, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(progress);
            return TaskRunRecorder.RunAsync(_metrics, TaskRunRecorder.DeezerSync, () => RunAsync(progress, cancellationToken), () => DateTimeOffset.UtcNow);
        }

        private async Task RunAsync(IProgress<double> progress, CancellationToken cancellationToken)
        {
            progress.Report(0);

            // Tracks Jellyfin probed before their tags landed can never match; queue a re-read so the
            // NEXT run folds them in (the refresh is asynchronous).
            _repair.RefreshUntagged();

            var subscriptions = Plugin.GetConfiguration().DeezerSubscriptions;
            if (subscriptions.Length == 0)
            {
                _logger.LogInformation("Deezer sync: no subscriptions to sync.");
                DeezerSubscriptionCensus.Record(_metrics, Array.Empty<SubscriptionFate>());
                progress.Report(100);
                return;
            }

            var totalAdded = 0;
            var failed = 0;
            var toGrab = new List<DeezerTrack>();
            var fates = new List<SubscriptionFate>(subscriptions.Length);
            for (var i = 0; i < subscriptions.Length; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var (outcome, ok, fate) = await SyncOneAsync(subscriptions[i], cancellationToken).ConfigureAwait(false);
                totalAdded += outcome.Added;
                toGrab.AddRange(outcome.FreshMissing);
                failed += ok ? 0 : 1;
                fates.Add(fate);
                progress.Report((i + 1) * 100.0 / subscriptions.Length);
            }

            DeezerSubscriptionCensus.Record(_metrics, fates);

            // ONE import for the whole run: 21 concurrent imports locked the grabber's SQLite database
            // ("database is locked") and four of them died with lines never requested.
            var queued = await _importService.GrabAsync(toGrab, cancellationToken).ConfigureAwait(false);

            _logger.LogInformation(
                "Deezer sync complete: {Count} subscription(s), {Added} track(s) added, {Failed} failed, {Queued} new missing track(s) queued to grab.",
                subscriptions.Length,
                totalAdded,
                failed,
                queued);
        }

        /// <summary>Triage, then sync one subscription; never throws past a single subscription.</summary>
        private async Task<(SyncOutcome Outcome, bool Ok, SubscriptionFate Fate)> SyncOneAsync(DeezerSubscription sub, CancellationToken cancellationToken)
        {
            var ownerExists = _userManager.GetUserById(sub.UserId) != null;
            var playlistExists = Guid.TryParse(sub.JellyfinPlaylistId, out var pid) && _libraryManager.GetItemById(pid) is Playlist;
            var fate = SubscriptionTriage.Classify(ownerExists, playlistExists);
            switch (fate)
            {
                case SubscriptionFate.OwnerGone:
                    _logger.LogWarning("Deezer sync: owner {User} of subscription {Id} no longer exists; pruning it.", sub.UserId, sub.DeezerPlaylistId);
                    DeezerSubscriptionStore.Remove(sub.UserId, sub.DeezerPlaylistId);
                    return (SyncOutcome.Nothing, true, fate);
                case SubscriptionFate.PlaylistGone:
                    _logger.LogWarning("Deezer sync: playlist {Playlist} for subscription {Id} is gone; skipping.", sub.JellyfinPlaylistId, sub.DeezerPlaylistId);
                    return (SyncOutcome.Nothing, true, fate);
                default:
                    break;
            }

            try
            {
                return (await _importService.SyncSubscriptionAsync(sub, cancellationToken).ConfigureAwait(false), true, fate);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Deezer sync: subscription {Id} failed; continuing with the rest.", sub.DeezerPlaylistId);
                return (SyncOutcome.Nothing, false, fate);
            }
        }
    }
}
