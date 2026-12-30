using System;
using System.Diagnostics.CodeAnalysis;
using System.Net.Http;
using Jellyfin.Plugin.CadenceConfig.AppleMusic;
using Jellyfin.Plugin.CadenceConfig.Bookmarks;
using Jellyfin.Plugin.CadenceConfig.BooksDiscover;
using Jellyfin.Plugin.CadenceConfig.Community;
using Jellyfin.Plugin.CadenceConfig.Covers;
using Jellyfin.Plugin.CadenceConfig.Deezer;
using Jellyfin.Plugin.CadenceConfig.Discover;
using Jellyfin.Plugin.CadenceConfig.Grab;
using Jellyfin.Plugin.CadenceConfig.Lidarr;
using Jellyfin.Plugin.CadenceConfig.Metrics;
using Jellyfin.Plugin.CadenceConfig.Ratings;
using Jellyfin.Plugin.CadenceConfig.Scores;
using Jellyfin.Plugin.CadenceConfig.Shelf;
using Jellyfin.Plugin.CadenceConfig.Storyteller;
using Jellyfin.Plugin.CadenceConfig.Sync;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Controller;
using MediaBrowser.Controller.Plugins;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.CadenceConfig.Registration
{
    /// <summary>
    /// Registers CadenceConfig services into Jellyfin's DI container at startup — the named HTTP
    /// client the Lidarr proxy uses to reach Lidarr, the Deezer/grab services, and the Storyteller bridge.
    /// </summary>
    [ExcludeFromCodeCoverage]
    public sealed class CadenceConfigRegistrator : IPluginServiceRegistrator
    {
        /// <inheritdoc />
        public void RegisterServices(IServiceCollection serviceCollection, IServerApplicationHost applicationHost)
        {
            // Metrics: a live registry only when CADENCE_METRICS_ENABLED=true is in the process environment
            // (read once, here); otherwise the no-op, so nothing below ever checks the gate. Registered
            // FIRST so the named client's handler is in place before anything resolves the factory.
            var metrics = MetricsFactory.Create(MetricsGate.FromEnvironment(), typeof(Plugin).Assembly.GetName().Version);
            serviceCollection.AddSingleton(metrics);
            CadenceHttpClient.Register(serviceCollection, metrics, Plugin.GetConfiguration);

            // Playlist import reads Deezer (no key) or Apple Music (the admin's own key).
            serviceCollection.AddSingleton<DeezerClient>();
            serviceCollection.AddSingleton(sp => new AppleMusicApi(
                sp.GetRequiredService<IHttpClientFactory>(),
                () => AppleMusicCredentials.FromConfiguration(Plugin.GetConfiguration()),
                () => DateTimeOffset.UtcNow,
                sp.GetRequiredService<ILogger<AppleMusicApi>>()));
            serviceCollection.AddSingleton<AppleMusicPlaylistClient>();
            serviceCollection.AddSingleton<PlaylistSource>();

            // Shared by the import controller (one-shot) and the sync scheduled task (recurring).
            serviceCollection.AddSingleton<PlaylistWriter>();
            serviceCollection.AddSingleton<DeezerImportService>();

            // Discover: Deezer's public catalog + Lidarr's tracked artists, decorated against what Cadence has.
            serviceCollection.AddSingleton<IDeezerCatalog, DeezerCatalogClient>();
            serviceCollection.AddSingleton<ILidarrArtists>(sp => new LidarrArtistClient(
                sp.GetRequiredService<IHttpClientFactory>(),
                Plugin.GetConfiguration,
                sp.GetRequiredService<ILogger<LidarrArtistClient>>()));
            serviceCollection.AddSingleton<IDiscoverLibrary, JellyfinDiscoverLibrary>();
            serviceCollection.AddSingleton(sp => new DiscoverService(
                sp.GetRequiredService<IDeezerCatalog>(),
                sp.GetRequiredService<ILidarrArtists>(),
                sp.GetRequiredService<IDiscoverLibrary>(),
                () => DateTimeOffset.UtcNow,
                metrics));

            // Discover books: the catalog (Hardcover with the admin's token, Open Library behind it) and
            // BookGrab (URL only, no key — proxied so it never reaches a client), decorated against the
            // Books library and the 24 h memory of grabs this plugin queued.
            serviceCollection.AddSingleton(sp => new HardcoverCatalog(
                sp.GetRequiredService<IHttpClientFactory>(),
                () => Plugin.GetConfiguration().HardcoverApiToken,
                () => DateTimeOffset.UtcNow,
                sp.GetRequiredService<ILogger<HardcoverCatalog>>()));
            serviceCollection.AddSingleton<OpenLibraryCatalog>();
            serviceCollection.AddSingleton<IBookCatalog>(sp => new BookCatalogChain(
                sp.GetRequiredService<HardcoverCatalog>(),
                () => sp.GetRequiredService<HardcoverCatalog>().IsConfigured,
                sp.GetRequiredService<OpenLibraryCatalog>()));
            serviceCollection.AddSingleton<IBookGrabClient>(sp => new BookGrabClient(
                sp.GetRequiredService<IHttpClientFactory>(),
                Plugin.GetConfiguration,
                sp.GetRequiredService<ILogger<BookGrabClient>>()));
            serviceCollection.AddSingleton<IAudiobookLibrary, JellyfinAudiobookLibrary>();
            serviceCollection.AddSingleton(_ => new RecentGrabs(() => DateTimeOffset.UtcNow));
            serviceCollection.AddSingleton(sp => new BooksDiscoverService(
                sp.GetRequiredService<IBookCatalog>(),
                sp.GetRequiredService<IBookGrabClient>(),
                sp.GetRequiredService<IAudiobookLibrary>(),
                sp.GetRequiredService<RecentGrabs>(),
                () => DateTimeOffset.UtcNow,
                metrics));

            // Generates mosaic/name covers for art-less playlists (PlaylistCoverTask runs it).
            serviceCollection.AddSingleton<PlaylistCoverService>();

            // Music Grabber: fetch Deezer-missing tracks server-side during import (the grabber tags
            // + files them from the metadata we pass, so no tagging is needed on our side).
            serviceCollection.AddSingleton<MusicGrabberClient>();
            serviceCollection.AddSingleton<GrabFulfillmentService>();
            serviceCollection.AddSingleton<UntaggedRepair>();

            // Storyteller (Whispersync + read-along): the API client, the per-user book catalog, the
            // timeline builder with its on-disk cache, Jellyfin plumbing, and the two bridge halves —
            // PositionBridge pushes saved positions as they happen; StorytellerSyncTask pulls on a timer.
            serviceCollection.AddSingleton<StorytellerClient>();
            serviceCollection.AddSingleton<StorytellerAccounts>();
            serviceCollection.AddSingleton<ILinkWriter, PluginLinkWriter>();
            serviceCollection.AddSingleton<UserProvisioner>();
            serviceCollection.AddSingleton<BookCatalog>();
            serviceCollection.AddSingleton(sp => new TimelineCache(
                System.IO.Path.Combine(sp.GetRequiredService<IApplicationPaths>().CachePath, "cadence-storyteller")));
            serviceCollection.AddSingleton<TimelineBuilder>();
            serviceCollection.AddSingleton<JellyfinBooks>();
            serviceCollection.AddSingleton<ReadAlongService>();
            serviceCollection.AddSingleton<LibraryResponseCache>();
            serviceCollection.AddSingleton<ReadAlongLibraryService>();
            serviceCollection.AddSingleton<PositionService>();
            serviceCollection.AddSingleton<IHostedService, PositionBridge>();

            // Per-user book ratings: one JSON file under the server's data directory (user data, not
            // admin config), read-modify-written under the service's lock.
            serviceCollection.AddSingleton<IBookRatingRepository>(sp => new JsonBookRatingRepository(
                System.IO.Path.Combine(sp.GetRequiredService<IApplicationPaths>().DataPath, "cadence-config", "book-ratings.json"),
                sp.GetRequiredService<ILogger<JsonBookRatingRepository>>()));
            serviceCollection.AddSingleton(sp => new BookRatingsService(
                sp.GetRequiredService<IBookRatingRepository>(),
                () => DateTimeOffset.UtcNow,
                metrics));

            // Per-user bookshelves: the same shape as ratings, their own file.
            serviceCollection.AddSingleton<IBookShelfRepository>(sp => new JsonBookShelfRepository(
                System.IO.Path.Combine(sp.GetRequiredService<IApplicationPaths>().DataPath, "cadence-config", "book-shelf.json"),
                sp.GetRequiredService<ILogger<JsonBookShelfRepository>>()));
            serviceCollection.AddSingleton(sp => new BookShelfService(
                sp.GetRequiredService<IBookShelfRepository>(),
                () => DateTimeOffset.UtcNow,
                metrics));

            // Requested books: who asked Cadence for what (a queued grab), resolved against the audiobook
            // library on every shelf read and moved onto the requester's shelf when the book has arrived.
            serviceCollection.AddSingleton<IShelfRequestRepository>(sp => new JsonShelfRequestRepository(
                System.IO.Path.Combine(sp.GetRequiredService<IApplicationPaths>().DataPath, "cadence-config", "shelf-requests.json"),
                sp.GetRequiredService<ILogger<JsonShelfRequestRepository>>()));
            serviceCollection.AddSingleton(sp => new ShelfRequestService(
                sp.GetRequiredService<IShelfRequestRepository>(),
                sp.GetRequiredService<BookShelfService>(),
                () => DateTimeOffset.UtcNow,
                metrics));

            // From the community: every enabled user's play state over the audiobook library (Jellyfin hides
            // other users' state from clients, so the plugin aggregates it) plus the rating and shelf stores,
            // built into one feed kept 5 minutes; Mine is stamped per caller on read.
            serviceCollection.AddSingleton<IReaderStates, JellyfinReaderStates>();
            serviceCollection.AddSingleton(sp => new CommunityService(
                sp.GetRequiredService<IReaderStates>(),
                sp.GetRequiredService<IBookRatingRepository>(),
                sp.GetRequiredService<IBookShelfRepository>(),
                () => DateTimeOffset.UtcNow,
                metrics));

            // Community book scores: Hardcover (admin token, read per call) then Open Library, each spaced
            // to about one request a second, verdicts cached as JSON under the server's data directory.
            serviceCollection.AddSingleton(sp => new BookScoreStore(
                System.IO.Path.Combine(sp.GetRequiredService<IApplicationPaths>().DataPath, "cadence-config", "book-scores.json")));
            serviceCollection.AddSingleton(sp => new ScoreResolver(
                new (IScoreProvider, ScoreThrottle)[]
                {
                    (new HardcoverProvider(sp.GetRequiredService<IHttpClientFactory>(), () => Plugin.GetConfiguration().HardcoverApiToken), ScoreThrottle.RealTime(TimeSpan.FromSeconds(1.1))),
                    (new OpenLibraryProvider(sp.GetRequiredService<IHttpClientFactory>()), ScoreThrottle.RealTime(TimeSpan.FromSeconds(1))),
                },
                () => DateTimeOffset.UtcNow,
                metrics));
            serviceCollection.AddSingleton<ScoreRefreshService>();

            // Per-user audiobook bookmarks: the same shape as ratings, their own file.
            serviceCollection.AddSingleton<IBookBookmarkRepository>(sp => new JsonBookBookmarkRepository(
                System.IO.Path.Combine(sp.GetRequiredService<IApplicationPaths>().DataPath, "cadence-config", "book-bookmarks.json"),
                sp.GetRequiredService<ILogger<JsonBookBookmarkRepository>>()));
            serviceCollection.AddSingleton(sp => new BookBookmarksService(
                sp.GetRequiredService<IBookBookmarkRepository>(),
                () => DateTimeOffset.UtcNow,
                Guid.NewGuid));
        }
    }
}
