# Architecture

How the Cadence client, Jellyfin, this plugin and every upstream service fit together. Node ids
(`client`, `jellyfin`, `plugin`, `lidarr`, `bookgrab`, `deezer`, `applemusic`, `hardcover`,
`openlibrary`, `storyteller`, `musicgrabber`) are stable: the homelab Grafana dashboards colour
nodes by id and the `dependency` label of `cadence_upstream_requests_total` uses the same spelling.

```mermaid
flowchart LR
    client["Cadence client<br/>(web PWA · iOS)"]
    jellyfin["Jellyfin 12 server"]
    plugin["CadenceConfig plugin<br/>/Cadence/*"]

    client -->|"GET /Cadence/Config (runtime config, Telemetry flag)<br/>Lidarr proxy · Deezer import · Discover · Books · Ratings · Bookmarks<br/>Storyteller link · read-along · POST /Cadence/Rum (allowlisted events)"| jellyfin
    jellyfin -->|"routes /Cadence/* · DI · scheduled tasks · UserDataSaved events"| plugin

    plugin -->|"GET/POST /api/v1 search · artist/album adds (X-Api-Key injected server-side)"| lidarr["Lidarr"]
    plugin -->|"status · MAM/Usenet search · POST /api/grab (URL only, LAN)"| bookgrab["BookGrab"]
    plugin -->|"public playlists · charts · editorial · search (no key)"| deezer["Deezer API"]
    plugin -->|"catalog playlists + songs (admin's MusicKit key signs tokens)"| applemusic["Apple Music API"]
    plugin -->|"GraphQL: trending · popular new · search · scores (admin token)"| hardcover["Hardcover"]
    plugin -->|"works · search · ratings (no key)"| openlibrary["Open Library"]
    plugin -->|"login · books · positions (per-user token) · readaloud manifest + chapters"| storyteller["Storyteller"]
    plugin -->|"POST /api/bulk-import-async 'Artist - Title' lines (X-API-Key)"| musicgrabber["Music Grabber"]

    subgraph tasks["Scheduled tasks (IScheduledTask)"]
        deezer_sync["deezer_sync<br/>Sync Imported Playlists"]
        book_scores["book_scores<br/>Refresh community book scores"]
        playlist_covers["playlist_covers<br/>Generate Playlist Covers"]
        storyteller_sync["storyteller_sync<br/>Sync Storyteller positions"]
    end

    deezer_sync -->|"re-match subscriptions · add owned tracks"| plugin
    book_scores -->|"stale books → providers → book-scores.json"| plugin
    playlist_covers -->|"mosaic / name tile → Primary image"| plugin
    storyteller_sync -->|"pull newer positions into saved playback position"| plugin

    prometheus["Prometheus<br/>(optional, CADENCE_METRICS_ENABLED=true)"] -.->|"GET /Cadence/Metrics<br/>Authorization: MediaBrowser Token=admin api key"| jellyfin
```

## Where each metric is recorded

| Metric | Recorded by |
|---|---|
| `cadence_upstream_requests_total`, `cadence_upstream_request_duration_seconds` | `Metrics/UpstreamMetricsHandler` — the one `DelegatingHandler` on the named "CadenceConfig" `HttpClient` (`Registration/CadenceHttpClient`); host → `dependency` via `UpstreamClassifier`, result → `outcome` via `UpstreamOutcomeRule` |
| `cadence_task_runs_total`, `cadence_task_last_success_timestamp_seconds`, `cadence_task_last_duration_seconds` | `Metrics/TaskRunRecorder.RunAsync` wrapping each task's `ExecuteAsync` |
| `cadence_deezer_subscriptions{status}` | `DeezerSyncTask` after each run, from `SubscriptionFate` (`sync`, `owner_gone`, `playlist_gone`) via `DeezerSubscriptionCensus` |
| `cadence_deezer_sync_tracks_total{result}` | `DeezerImportService.SyncSubscriptionAsync` (`matched`, `missing`); `GrabFulfillmentService` (`grabbed`, `grab_failed`) |
| `cadence_deezer_imports_total{source,outcome}` | `DeezerImportService.ImportAsync` (`deezer`/`applemusic` × `ok`/`error`) |
| `cadence_lidarr_requests_total{outcome}` | `LidarrProxyController`, POSTs only (`ok`, `rejected`, `error`) |
| `cadence_lidarr_tracked_artists` | `DiscoverService` whenever Lidarr's artist list is read |
| `cadence_book_grabs_total{source,outcome}` | `BooksDiscoverService.GrabAsync` (`mam`/`usenet` × `queued`/`failed`) |
| `cadence_books_in_library` | `BooksDiscoverService` whenever it takes the `IAudiobookLibrary` snapshot |
| `cadence_storyteller_links{state}` | `StorytellerSyncTask` each run, from `LinkState` via `StorytellerLinkCensus` |
| `cadence_storyteller_position_pushes_total{outcome}` | `PositionBridge` (`PushDecision` / `PutPositionOutcome` lowercased) |
| `cadence_score_refreshes_total{provider,outcome}` | `ScoreResolver`, once per provider asked |
| `cadence_ratings_total` | `BookRatingsService` on every load/save |
| `cadence_shelf_total` | `BookShelfService` on every load/save |
| `cadence_shelf_requests_pending` | `ShelfRequestService` on every load/save (stored requests, all users) |
| `cadence_book_community_items` | `CommunityService` each time it rebuilds the From-the-community feed (every 5 min at most) |
| `cadence_playlist_covers_generated_total` | `PlaylistCoverService` per cover written |
| `cadence_client_events_total{event}` | `RumController` → `RumIngest` (allowlist in `RumEventAllowlist`) |
| `cadence_build_info{version}` | `MetricsFactory.Create` at startup, from the plugin assembly version |
