using Jellyfin.Plugin.CadenceConfig.AppleMusic;
using Jellyfin.Plugin.CadenceConfig.Configuration;

namespace Jellyfin.Plugin.CadenceConfig.Config
{
    /// <summary>
    /// The runtime config the Cadence client fetches at sign-in and merges into its
    /// <c>window.__CADENCE_CONFIG__</c>. Non-secret values only: no API key is EVER included (not
    /// Lidarr's, not Music Grabber's) — every signed-in Jellyfin user can read this response.
    /// <see cref="LidarrProxy"/> tells the client the proxy endpoint is available instead.
    /// </summary>
    public class CadenceConfigResult
    {
        /// <summary>
        /// Gets or sets the marlin-search base URL (empty when unset). marlin's /search is
        /// unauthenticated, so this is safe to hand to any client.
        /// </summary>
        public string MarlinUrl { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the optional sign-up URL for the client's sign-in screen (empty when unset).
        /// </summary>
        public string SignupUrl { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the optional Google Cast receiver app id (empty when unset).
        /// </summary>
        public string CastReceiverAppId { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the server's Lidarr "request music" proxy is
        /// available (Lidarr URL + key are both configured). The client shows the Requests feature
        /// and calls the plugin's proxy endpoint; the key itself is never sent.
        /// </summary>
        public bool LidarrProxy { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the Deezer playlist-import endpoint is available.
        /// Always true when this plugin is installed — Deezer's public playlist API needs no config
        /// or key — so the client can surface the "import a Deezer playlist" flow.
        /// </summary>
        public bool DeezerImport { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the import endpoint also accepts Apple Music playlists
        /// (the admin has entered Apple Music credentials, which themselves are never returned).
        /// </summary>
        public bool AppleMusicImport { get; set; }

        /// <summary>
        /// Gets a value indicating whether the retired precomputed Home-shelves endpoint
        /// (GET /Cadence/Home) is available. ALWAYS false: the endpoint was removed because native
        /// Jellyfin 12 queries are fast enough. Kept on the wire as an explicit <c>false</c> so
        /// Cadence clients already in the wild (which only take the plugin path on an explicit
        /// <c>true</c>) stay on their native Home path and never call the missing endpoint.
        /// </summary>
        public bool HomeShelves => false;

        /// <summary>
        /// Gets a value indicating whether the retired precomputed audiobook-library endpoint
        /// (GET /Cadence/Audiobooks) is available. ALWAYS false for the same reason as
        /// <see cref="HomeShelves"/>: old clients keep using the native AudioBook query.
        /// </summary>
        public bool Audiobooks => false;

        /// <summary>
        /// Gets or sets the Music Grabber base URL (empty when unset). The URL only — its API key
        /// stays server-side (it is used by the Deezer import's grab fulfillment), because handing it
        /// to every signed-in user let any of them drive the grabber directly.
        /// </summary>
        public string MusicGrabberUrl { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the Storyteller bridge is configured (a Storyteller
        /// URL is set). The client then shows "Connect Storyteller" in Settings and "Read along" for
        /// audiobooks; whether THIS user is linked is a separate, caller-scoped call.
        /// </summary>
        public bool Storyteller { get; set; }

        /// <summary>
        /// Gets a value indicating whether per-user book ratings (<c>/Cadence/Books/*</c>) are
        /// available. ALWAYS true: the plugin serving this response is the ratings' host and they
        /// need no configuration. Clients hide every rating control when this is absent or false.
        /// </summary>
        public bool BookRatings => true;

        /// <summary>
        /// Gets or sets a value indicating whether <c>GET /Cadence/Books/Scores</c> serves community book
        /// scores (the admin left the feature on). The client then shows a rating on each book; whether a
        /// Hardcover token is set is NOT exposed — the source is named per score instead.
        /// </summary>
        public bool BookScores { get; set; }

        /// <summary>
        /// Gets a value indicating whether per-user audiobook bookmarks
        /// (<c>/Cadence/Books/{itemId}/Bookmarks</c>) are available. ALWAYS true for the same reason as
        /// <see cref="BookRatings"/>: nothing to configure. Clients hide the bookmark controls otherwise.
        /// </summary>
        public bool BookBookmarks => true;

        /// <summary>
        /// Gets a value indicating whether per-user bookshelves (<c>/Cadence/Books/Shelf</c>,
        /// <c>/Cadence/Books/{itemId}/Shelf</c>) are available. ALWAYS true for the same reason as
        /// <see cref="BookRatings"/>: the plugin serving this response hosts them and nothing needs
        /// configuring. Clients without this flag keep showing every book as their library.
        /// </summary>
        public bool BookShelf => true;

        /// <summary>
        /// Gets a value indicating whether the "From the community" books feed
        /// (<c>GET /Cadence/Books/Discover/Community</c>) is available. ALWAYS true for the same reason as
        /// <see cref="BookShelf"/>: it is built from this server's own play state, ratings and shelves and
        /// needs no configuration. Clients without this flag show no community shelf on Discover.
        /// </summary>
        public bool BookCommunity => true;

        /// <summary>
        /// Gets a value indicating whether the Discover endpoints (<c>/Cadence/Discover/*</c>) are
        /// available. ALWAYS true: they read Deezer's public catalog, which needs no key. The client
        /// still gates Follow on <see cref="DeezerImport"/> and Add to Cadence on <see cref="LidarrProxy"/>.
        /// </summary>
        public bool Discover => true;

        /// <summary>
        /// Gets a value indicating whether the Discover books endpoints (<c>/Cadence/Books/Discover/*</c>)
        /// are available. ALWAYS true: the catalog falls back to Open Library, which needs no key (Hardcover
        /// is used when the admin's token is set, which is not exposed). Adding a book is gated by <see cref="BookGrab"/>.
        /// </summary>
        public bool BookDiscover => true;

        /// <summary>
        /// Gets or sets a value indicating whether a book can be added to Cadence (a BookGrab URL is
        /// configured). The client hides "Add to Cadence" for books otherwise. The URL itself is never sent.
        /// </summary>
        public bool BookGrab { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the server collects metrics (the Jellyfin process has
        /// <c>CADENCE_METRICS_ENABLED=true</c>). Only then does the client report its allowlisted usage
        /// events to <c>POST /Cadence/Rum</c>; otherwise it sends nothing and the endpoint is a 404.
        /// </summary>
        public bool Telemetry { get; set; }

        /// <summary>
        /// Builds the client-facing config from the plugin configuration, deliberately omitting every
        /// API key and only surfacing a boolean for whether the Lidarr proxy is usable. Telemetry reads off.
        /// </summary>
        /// <param name="config">The plugin configuration.</param>
        /// <returns>The non-secret config for the client.</returns>
        public static CadenceConfigResult FromConfiguration(PluginConfiguration config) => FromConfiguration(config, telemetry: false);

        /// <summary>
        /// Builds the client-facing config from the plugin configuration and the metrics gate.
        /// </summary>
        /// <param name="config">The plugin configuration.</param>
        /// <param name="telemetry">Whether metrics (and so the RUM endpoint) are enabled on this server.</param>
        /// <returns>The non-secret config for the client.</returns>
        public static CadenceConfigResult FromConfiguration(PluginConfiguration config, bool telemetry)
        {
            return new CadenceConfigResult
            {
                Telemetry = telemetry,
                MarlinUrl = config.MarlinUrl ?? string.Empty,
                SignupUrl = config.SignupUrl ?? string.Empty,
                CastReceiverAppId = config.CastReceiverAppId ?? string.Empty,
                LidarrProxy = !string.IsNullOrWhiteSpace(config.LidarrUrl)
                    && !string.IsNullOrWhiteSpace(config.LidarrApiKey),
                DeezerImport = true, // plugin serving this response IS the import endpoint's host
                AppleMusicImport = AppleMusicCredentials.FromConfiguration(config).IsComplete,
                MusicGrabberUrl = config.MusicGrabberUrl ?? string.Empty,
                Storyteller = !string.IsNullOrWhiteSpace(config.StorytellerUrl),
                BookScores = config.BookScoresEnabled,
                BookGrab = !string.IsNullOrWhiteSpace(config.BookGrabUrl),
            };
        }
    }
}
