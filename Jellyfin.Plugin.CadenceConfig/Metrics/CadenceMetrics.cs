using System.Collections.Generic;

namespace Jellyfin.Plugin.CadenceConfig.Metrics
{
    /// <summary>
    /// Every metric this plugin emits, by name — the contract the homelab dashboards are written against
    /// (see <c>docs/architecture.md</c> and the README's "Metrics" section). Names, label names and label
    /// values are part of that contract: change them only together with the dashboards.
    /// </summary>
    public static class CadenceMetrics
    {
        /// <summary>Gauge = 1 with the plugin version as a label.</summary>
        public const string BuildInfo = "cadence_build_info";

        /// <summary>Counter of every outbound HTTP call through the named client, by dependency and outcome.</summary>
        public const string UpstreamRequests = "cadence_upstream_requests_total";

        /// <summary>Histogram of outbound HTTP call duration, by dependency.</summary>
        public const string UpstreamRequestDuration = "cadence_upstream_request_duration_seconds";

        /// <summary>Counter of scheduled task runs, by task and outcome.</summary>
        public const string TaskRuns = "cadence_task_runs_total";

        /// <summary>Gauge: unix seconds of each task's last successful run.</summary>
        public const string TaskLastSuccess = "cadence_task_last_success_timestamp_seconds";

        /// <summary>Gauge: seconds each task's last run took.</summary>
        public const string TaskLastDuration = "cadence_task_last_duration_seconds";

        /// <summary>Gauge of saved Deezer/Apple Music subscriptions by their fate at the last sync.</summary>
        public const string DeezerSubscriptions = "cadence_deezer_subscriptions";

        /// <summary>Counter of tracks seen by the sync, by result.</summary>
        public const string DeezerSyncTracks = "cadence_deezer_sync_tracks_total";

        /// <summary>Counter of one-shot playlist imports, by source and outcome.</summary>
        public const string DeezerImports = "cadence_deezer_imports_total";

        /// <summary>Counter of writes proxied to Lidarr, by outcome.</summary>
        public const string LidarrRequests = "cadence_lidarr_requests_total";

        /// <summary>Gauge: artists Lidarr tracked when last read.</summary>
        public const string LidarrTrackedArtists = "cadence_lidarr_tracked_artists";

        /// <summary>Counter of books sent to BookGrab, by source and outcome.</summary>
        public const string BookGrabs = "cadence_book_grabs_total";

        /// <summary>Gauge: audiobook items in the library snapshot.</summary>
        public const string BooksInLibrary = "cadence_books_in_library";

        /// <summary>Gauge of Jellyfin users by Storyteller link state.</summary>
        public const string StorytellerLinks = "cadence_storyteller_links";

        /// <summary>Counter of position pushes to Storyteller, by outcome.</summary>
        public const string StorytellerPositionPushes = "cadence_storyteller_position_pushes_total";

        /// <summary>Counter of score provider look-ups, by provider and outcome.</summary>
        public const string ScoreRefreshes = "cadence_score_refreshes_total";

        /// <summary>Gauge: stored book ratings.</summary>
        public const string RatingsTotal = "cadence_ratings_total";

        /// <summary>Gauge: stored bookshelf entries (one per user and book).</summary>
        public const string ShelfTotal = "cadence_shelf_total";

        /// <summary>Gauge: stored shelf requests still waiting for their book (all users).</summary>
        public const string ShelfRequestsPending = "cadence_shelf_requests_pending";

        /// <summary>Gauge: items in the last built "From the community" books feed (at most 20).</summary>
        public const string BookCommunityItems = "cadence_book_community_items";

        /// <summary>Counter of playlist covers generated.</summary>
        public const string PlaylistCoversGenerated = "cadence_playlist_covers_generated_total";

        /// <summary>Counter of client (RUM) events, by allowlisted event name.</summary>
        public const string ClientEvents = "cadence_client_events_total";

        /// <summary>Upper bounds of the upstream duration histogram, in seconds.</summary>
        public static readonly IReadOnlyList<double> UpstreamBuckets = new[] { 0.05, 0.1, 0.25, 0.5, 1, 2.5, 5, 10, 30 };

        /// <summary>Gets every descriptor, in exposition order.</summary>
        public static IReadOnlyList<MetricDescriptor> All { get; } = new[]
        {
            MetricDescriptor.Gauge(BuildInfo, "CadenceConfig plugin version (always 1).", "version"),
            MetricDescriptor.Counter(UpstreamRequests, "Outbound HTTP requests through the CadenceConfig client, by dependency and outcome.", "dependency", "outcome"),
            MetricDescriptor.Histogram(UpstreamRequestDuration, "Outbound HTTP request duration in seconds, by dependency.", UpstreamBuckets, "dependency"),
            MetricDescriptor.Counter(TaskRuns, "Scheduled task runs, by task and outcome.", "task", "outcome"),
            MetricDescriptor.Gauge(TaskLastSuccess, "Unix time of the last successful run of each scheduled task.", "task"),
            MetricDescriptor.Gauge(TaskLastDuration, "Seconds the last run of each scheduled task took.", "task"),
            MetricDescriptor.Gauge(DeezerSubscriptions, "Saved playlist subscriptions by their fate at the last sync.", "status"),
            MetricDescriptor.Counter(DeezerSyncTracks, "Tracks handled by playlist sync, by result.", "result"),
            MetricDescriptor.Counter(DeezerImports, "One-shot playlist imports, by source and outcome.", "source", "outcome"),
            MetricDescriptor.Counter(LidarrRequests, "Writes proxied to Lidarr, by outcome.", "outcome"),
            MetricDescriptor.Gauge(LidarrTrackedArtists, "Artists Lidarr tracked when last read."),
            MetricDescriptor.Counter(BookGrabs, "Books sent to BookGrab, by source and outcome.", "source", "outcome"),
            MetricDescriptor.Gauge(BooksInLibrary, "Audiobook items in the library snapshot."),
            MetricDescriptor.Gauge(StorytellerLinks, "Jellyfin users by Storyteller link state.", "state"),
            MetricDescriptor.Counter(StorytellerPositionPushes, "Position pushes to Storyteller, by outcome.", "outcome"),
            MetricDescriptor.Counter(ScoreRefreshes, "Community score look-ups, by provider and outcome.", "provider", "outcome"),
            MetricDescriptor.Gauge(RatingsTotal, "Stored per-user book ratings."),
            MetricDescriptor.Gauge(ShelfTotal, "Stored per-user bookshelf entries."),
            MetricDescriptor.Gauge(ShelfRequestsPending, "Stored shelf requests still waiting for their book to reach Cadence."),
            MetricDescriptor.Gauge(BookCommunityItems, "Items in the last built From-the-community books feed."),
            MetricDescriptor.Counter(PlaylistCoversGenerated, "Playlist covers generated."),
            MetricDescriptor.Counter(ClientEvents, "Cadence client events reported through /Cadence/Rum, by event.", "event"),
        };
    }
}
