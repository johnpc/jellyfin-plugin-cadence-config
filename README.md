# Jellyfin Plugin: CadenceConfig

Configure the [Cadence](https://github.com/johnpc/cadence) music client for **every** user of your
Jellyfin server, from one place — the plugin dashboard. No one has to type URLs into Settings on
their phone, and no secret ever leaves the server.

## Scope

This plugin is an **extensions backend**, not a cache. Earlier versions precomputed Home shelves
(`/Cadence/Home`), the audiobook library (`/Cadence/Audiobooks`), and m4b chapters; those are gone
because native Jellyfin 12 queries are now fast enough (0.1–0.9 s cold on a 31k-song library) and
Jellyfin 12 exposes audiobook chapters natively. The plugin now only provides deployment config
(`/Cadence/Config`) and server-side extensions Jellyfin lacks: the Lidarr request proxy, Deezer and
Apple Music playlist import/sync (with Music Grabber fulfillment), generated playlist covers, and the
Storyteller bridge (Whispersync-style audiobook position sync + read-along text).
`/Cadence/Config` still reports `HomeShelves: false` and `Audiobooks: false` so older Cadence
clients stay on their native paths.

## What it does

Cadence is a Spotify-like client for a self-hosted Jellyfin server. Some of its features depend on
optional companion services (a Meilisearch/marlin search index, a Lidarr instance for requesting
missing music) that the client needs to be told about. On the web PWA those were injected by the
serving nginx, but the **native iOS app has no nginx** — so those features didn't work there, and
each user would otherwise have to configure URLs by hand.

This plugin fixes that by making the **Jellyfin server itself** the source of that config. Every
client — web and native — already signs in to Jellyfin, so it just asks the server:

- **`GET /Cadence/Config`** (authenticated) → the client's non-secret runtime config (plus `BookScores`,
  see "Community book scores" below):
  - `MarlinUrl` — Meilisearch/marlin base URL for faster search (its `/search` is unauthenticated,
    so no token is needed or sent)
  - `SignupUrl` — optional sign-up link for the sign-in screen
  - `CastReceiverAppId` — optional Google Cast receiver id
  - `LidarrProxy` — a boolean: whether the server's Lidarr request proxy is available
  - `BookRatings` — always `true`: the per-user book rating endpoints below are available
  - `BookBookmarks` — always `true`: the per-user audiobook bookmark endpoints below are available
  - `BookShelf` — always `true`: the per-user bookshelf endpoints below are available
  - `AppleMusicImport` — a boolean: whether playlist import also accepts Apple Music links
- **`GET|POST /Cadence/Lidarr/{path}`** (authenticated) → proxies "request missing music" calls to
  Lidarr, **injecting the Lidarr API key server-side**. The write-capable key is configured in the
  dashboard and never reaches a client. Restricted to a curated allowlist
  (`search` / `qualityprofile` / `metadataprofile` / `rootfolder` / `queue` / `artist` / `album`,
  GET+POST; plus `command` for POST only, so Discover can ask Lidarr to search for an album of an
  artist it already tracks) — delete/config endpoints and the command log stay unreachable.

## Configuration

Install the plugin, then open **Dashboard → Plugins → CadenceConfig** and set:

| Field | Purpose |
|-------|---------|
| Marlin search URL | Meilisearch/marlin base URL, or blank for native Jellyfin search |
| Sign-up URL | Optional registration link shown on the client's sign-in screen |
| Cast receiver app id | Optional custom Google Cast receiver |
| Lidarr URL | Lidarr base URL (e.g. `http://localhost:8686`) |
| Lidarr API key | Lidarr's API key — stays on the server, injected into proxied requests |
| BookGrab URL | BookGrab base URL (e.g. `http://10.0.0.14:3333`) for adding audiobooks from Discover books; proxied, never sent to clients |
| Apple Music Team ID, Key ID, Private key | Your own credentials; [how to get them](#getting-apple-music-credentials) |
| Apple Music storefront | Which country's catalog to read (default `us`) |

The Requests feature turns on automatically once both the Lidarr URL and API key are set.

### Getting Apple Music credentials

With these set, users can import Apple Music playlists as well as Deezer ones. Deezer's public API needs no key, but is reported to be closing in January 2027.

You need a paid [Apple Developer Program](https://developer.apple.com/programs/) membership, signed in
as the Account Holder or an Admin. An Apple Music subscription is not needed. One key works for all of
these plugins ([PopularTracks](https://github.com/johnpc/jellyfin-plugin-popular-tracks),
[CrowdMix](https://github.com/johnpc/jellyfin-plugin-crowdmix),
[CadenceConfig](https://github.com/johnpc/jellyfin-plugin-cadence-config)), so if you already made one,
reuse the same values.

1. **Copy your Team ID.** Open [Membership details](https://developer.apple.com/account#MembershipDetailsCard)
   and copy the 10-character **Team ID**.
2. **Register a Media ID.** Open [Identifiers](https://developer.apple.com/account/resources/identifiers/list),
   click **+**, choose **Media IDs** and click **Continue**. Enter any description (e.g. `Jellyfin`) and an
   identifier such as `media.com.example.jellyfin`. Turn on **MusicKit**, then click **Continue** and
   **Register**.
3. **Create the key.** Open [Keys](https://developer.apple.com/account/resources/authkeys/list), click **+**
   and enter a name. Tick **Media Services**, click **Configure** next to it, choose the Media ID from
   step 2 and click **Save**. Then click **Continue** and **Register**.
4. **Copy the Key ID and download the key.** The 10-character **Key ID** is shown under the key's name.
   Click **Download** to save the `.p8` file. Apple only lets you download it once, so keep a copy
   somewhere safe.
5. **Fill in the plugin settings.** In Jellyfin, open **Dashboard → Plugins → CadenceConfig** and enter:

   | Field | Value |
   |---|---|
   | Team ID | From step 1 |
   | Key ID | From step 4 |
   | Private key | Everything in the `.p8` file, including the `BEGIN` and `END` lines (open it in a text editor) |
   | Storefront | The two letters after `music.apple.com/` in your country's Apple Music links, e.g. `us` or `gb` |

6. **Save.** The change applies right away, with no restart.

If it doesn't work, search the Jellyfin log for `Apple Music`. "private key could not be read" means the
`.p8` text is incomplete; status `401` means the Team ID, Key ID and key don't belong together,
or that the key is new: Apple can take a few minutes to accept one everywhere.

The key stays on your Jellyfin server, where it signs short-lived tokens. Apple's own instructions:
[media identifier](https://developer.apple.com/help/account/configure-app-capabilities/create-a-media-identifier-and-private-key/),
[private key](https://developer.apple.com/help/account/keys/create-a-private-key/).

## Security

- The **Lidarr API key is never sent to a client.** `GET /Cadence/Config` returns only a boolean
  (`LidarrProxy`) indicating the proxy is available; the key is attached to outbound requests inside
  the Jellyfin server process only.
- The Lidarr proxy is **allowlisted** — only the read/add paths the request feature needs are
  reachable; DELETE/PUT and non-allowlisted resources (`config`, `system`, …) are refused, and
  `command` accepts POST only (queue a search), never GET (read the command log).
- The **Apple Music private key is never sent to a client** either; clients only see the
  `AppleMusicImport` boolean.
- Both endpoints require an authenticated Jellyfin user (`[Authorize]`).
- `MarlinUrl` is a non-secret (marlin's `/search` is unauthenticated by design), so it is safe to
  hand to any authenticated client.

## Book ratings (per user, stored on your server)

Cadence lets a listener rate an audiobook 1–5 stars. Jellyfin has no per-user numeric rating of
its own (only a thumbs up/down), so the plugin stores them: one JSON file under the server's data
directory (`data/cadence-config/book-ratings.json`), one record per (user, book). Nothing to
configure — `GET /Cadence/Config` advertises `BookRatings: true` as soon as the plugin is installed,
and the client shows its star controls only then.

Every endpoint is caller-scoped: the user comes from the verified token and there is no `userId`
parameter, so a user can only ever read or write their own ratings. The book is identified by its
first part's item id (the id Cadence uses for the whole book).

| Endpoint | What it does |
|----------|--------------|
| `GET /Cadence/Books/Ratings` | `{ Ratings: [{ ItemId, Rating, RatedAt }] }` — everything the caller has rated, most recent first |
| `PUT /Cadence/Books/{itemId}/Rating` | Body `{ Rating }`, a whole number 1–5 → the stored record. 400 for any other value, or a malformed item id |
| `DELETE /Cadence/Books/{itemId}/Rating` | Clears the caller's rating → 204, also when nothing was rated. 400 for a malformed item id |

## Your Bookshelf (per user, stored on your server)

**Cadence** is every audiobook on the server; **your bookshelf** is the books *you* chose to add —
what the Books tab shows, what Discover marks "On your bookshelf". Jellyfin has no per-user list of
this kind (favorites mean something else), so the plugin stores it: one JSON file under the server's
data directory (`data/cadence-config/book-shelf.json`), one record per (user, book) with the time it
was added. Nothing to configure — `GET /Cadence/Config` advertises `BookShelf: true` as soon as the
plugin is installed; a client without the flag keeps treating the whole catalog as the library.

Every endpoint is caller-scoped: the user comes from the verified token and there is no `userId`
parameter, so a user can only ever read or change their own shelf. The book is identified by its
first part's item id (the id Cadence uses for the whole book). Adding is idempotent — a book already
on the shelf keeps its original `AddedAt` — and removing a book that isn't there is a quiet 204.

| Endpoint | What it does |
|----------|--------------|
| `GET /Cadence/Books/Shelf` | `{ Books: [{ ItemId, AddedAt }], Pending: [{ Title, Author, RequestedAt }] }` — everything on the caller's shelf, most recently added first, and the books they asked for that haven't arrived (see *Requested books*). Before answering, every requested book Cadence now has is put on the shelf |
| `PUT /Cadence/Books/{itemId}/Shelf` | Empty body → 200 `{ ItemId, AddedAt }`, the entry now on the shelf (the EXISTING one when already shelved). 400 for a malformed item id |
| `DELETE /Cadence/Books/{itemId}/Shelf` | Takes the book off the shelf → 204, also when it wasn't on it. 400 for a malformed item id |
| `POST /Cadence/Books/Shelf` | Body `{ ItemIds: string[] }` → 200 `{ Books: [...], Pending: [...] }`, the caller's whole shelf after adding every id not already on it, in one write. 400 when any id is malformed or more than 500 ids are sent (nothing is written). The client uses this once per user and device to seed the shelf with books already started, finished, rated or favorited |

### Requested books

"Add to Cadence" on Discover asks BookGrab for the file, but a download takes a while and lands in
the shared catalog — nothing by itself puts the book on the shelf of the person who asked. So the
plugin remembers the request: when `POST /Cadence/Books/Discover/Grab` comes back *Queued*, the
caller's (title, author) is stored in `data/cadence-config/shelf-requests.json` (one record per user
and book; asking again just refreshes its time). There is no scheduled task — resolution is lazy. On
the next `GET /Cadence/Books/Shelf`, each of the caller's requests is looked up in the audiobook
library the same way Discover marks a book "On Cadence" (normalized title, an author name in common);
a hit is put on the shelf (idempotent — already shelved just closes the request) and the request is
dropped. Whatever is still missing comes back as `Pending`, most recently requested first, so the
client can show "Coming to your bookshelf". A request that is not fulfilled within 30 days is quietly
forgotten. The gauge `cadence_shelf_requests_pending` counts stored requests across all users.

| Endpoint | What it does |
|----------|--------------|
| `POST /Cadence/Books/Discover/Grab` | Unchanged on the wire; a *Queued* outcome also records the caller's request. A refused grab records nothing |
| `GET /Cadence/Books/Shelf` | `Pending: [{ Title, Author, RequestedAt }]` — the caller's requests Cadence has not fulfilled yet, after moving any that have arrived onto `Books` |
| `DELETE /Cadence/Books/Shelf/Pending?title=&author=` | The caller changed their mind: forgets the request → 204, also when there was none. 400 for a blank title. The download itself is **not** cancelled — the book still reaches Cadence, it just won't be shelved for them automatically |

## Bookmarks (per user, stored on your server)

While listening, a Cadence user marks a moment with one tap and may add a note later — the
audiobook equivalent of dog-earing a page. Jellyfin has no per-user annotation store, so the plugin
keeps them: one JSON file under the server's data directory (`data/cadence-config/book-bookmarks.json`),
one record per bookmark. Nothing to configure — `GET /Cadence/Config` advertises `BookBookmarks: true`
as soon as the plugin is installed, and the client shows its bookmark controls only then.

Every endpoint is caller-scoped: the user comes from the verified token and there is no `userId`
parameter, so a user can only ever read or change their own bookmarks. The book is identified by its
first part's item id (the id Cadence uses for the whole book); each bookmark also records the part
that was playing and the position inside it, plus the position in the whole book (what the list is
ordered by) and the chapter label when the client knew it.

| Endpoint | What it does |
|----------|--------------|
| `GET /Cadence/Books/{itemId}/Bookmarks` | `{ Bookmarks: [{ Id, ItemId, PartId, PositionSeconds, GlobalSeconds, Chapter, Note, CreatedAt }] }` — the caller's bookmarks in that book, earliest moment first |
| `POST /Cadence/Books/{itemId}/Bookmarks` | Body `{ PartId, PositionSeconds, GlobalSeconds, Chapter?, Note? }` → 201 + the stored record. 400 for a malformed id, a negative position, a chapter over 200 characters or a note over 2000 |
| `PATCH /Cadence/Books/{itemId}/Bookmarks/{id}` | Body `{ Note }` (blank clears it) → the record as now stored. 404 when it isn't the caller's bookmark in that book |
| `DELETE /Cadence/Books/{itemId}/Bookmarks/{id}` | Removes it → 204, also when already gone. 400 for a malformed id |

## Discover: what to add to Cadence, from Deezer

The Cadence client's **Discover** tab is served by `/Cadence/Discover/*`. Vocabulary, used exactly
this way in every response and in the client: **Cadence** is the server's catalog (something is
"on Cadence" or "not on Cadence yet"); **Your Library** is the user's own playlists, liked songs
and followed artists; **Deezer** is always named as the source. Every item carries one
`Availability` the server computed — `OnCadence` (Jellyfin has the MusicArtist / a MusicAlbum of
that title by that artist), `BeingAdded` (not on Cadence, but Lidarr already tracks the artist —
only ever reported when Lidarr is configured), or `NotOnCadence`. Name matching is case- and
diacritics-insensitive. Deezer's public API needs no key; when Deezer fails, the affected section
is empty (never a 5xx). All endpoints are `[Authorize]` and caller-scoped from the token.

| Endpoint | What it does |
|----------|--------------|
| `GET /Cadence/Discover/Playlists?q=` | `{ Items: [{ DeezerId, Title, Picture, TrackCount, Creator, Following, JellyfinPlaylistId }] }` — no `q`: Deezer's `chart/0/playlists` + `editorial/0/charts` shelf (distinct by id); with `q`: `search/playlist` (25). `Following` = the caller already imported it |
| `GET /Cadence/Discover/Playlists/{deezerId}/Coverage` | `{ DeezerId, Total, OnCadence, MissingArtists[≤50], Tracks[≤100]: [{ Title, Artist, Album, Availability, ItemId }] }` — the playlist's tracks matched against the library index (cached process-wide 5 min) |
| `GET /Cadence/Discover/Trending` | `{ Artists: [{ DeezerId, Name, Picture, Availability, JellyfinArtistId }], Albums: [{ DeezerId, Title, Artist, Cover, ReleaseDate, Availability, JellyfinAlbumId, JellyfinArtistId }] }` from `chart/0/artists` + `chart/0/albums` (20 each) |
| `GET /Cadence/Discover/NewReleases` | `{ Albums: DiscoverAlbum[], FollowedArtists }` — the caller's favorite MusicArtists (≤40, alphabetical) looked up on Deezer, releases (album/ep/single) of the last 90 days, newest first; cached per caller 6 h |
| `GET /Cadence/Config` | …plus `Discover: true` (always; the client gates Follow on `DeezerImport` and Add to Cadence on `LidarrProxy`) |

Following a playlist is the existing `POST /Cadence/Deezer/Import`; adding an artist is the Lidarr
proxy's `search` → `POST artist`; asking Lidarr to look for an album of an artist it already
tracks is the new `POST /Cadence/Lidarr/command` (`ArtistSearch` / `MissingAlbumSearch`).

The decisions are pure and tested — `NameKey`, `CatalogSnapshot`, `LidarrArtistIndex`,
`AvailabilityRule`, `DiscoverDecorator`, `DiscoverPlaylistMapper`, `PlaylistCoverageBuilder`,
`ReleaseWindow`, `FavoriteArtistPicker`, `SnapshotCache`, `CallerCache`, `DiscoverService` — over
the tested HTTP clients `DeezerCatalogClient` and `LidarrArtistClient`; `JellyfinDiscoverLibrary`
and `DiscoverController` are thin plumbing.

## Discover books: what to add to Cadence, from Hardcover and Open Library

The Books side of Discover is served by `/Cadence/Books/Discover/*`. Same vocabulary: a book is **on
Cadence** when the Jellyfin Books library has that audiobook (Cadence plays audiobooks, so this is
audiobooks only); **Add to Cadence** means picking an edition from **BookGrab** (MyAnonamouse search,
Transmission download) that lands in the Books library when the download and copy finish — the
narrator and format are always named so the user knows what they get; **Being added to Cadence** is a
grab this plugin itself queued in the last 24 h for that title and author (an in-memory record — there
is no Transmission read-back; a restart forgets). Every book carries one server-computed `Availability`:
`OnCadence` (an AudioBook whose normalized title matches — `BookMatcher.Normalize` over the album tag
and the item name, exact first then subtitle-tolerant — and, when both sides name an author, a shared
author name token), `BeingAdded` (recently grabbed), or `NotOnCadence`.

The catalog is **Hardcover first, Open Library as the fallback**: with the admin's Hardcover API token
set (the same one community book scores use), every list is read from Hardcover's GraphQL — readers,
ratings, genres, whether an audiobook edition exists; without a token, or when one Hardcover call
fails, Open Library (no key) answers that call. Each card says which (`Source`), and its `Key` names
the source (`hc:<id>` or `ol:<workKey>`) so the detail route reads from the right one. A catalog
failure leaves a section empty, never a 5xx. All endpoints are `[Authorize]` and caller-scoped from
the token.

```
DiscoverBook { Source: "Hardcover"|"OpenLibrary", Key, Title, Author, Cover, Year, ReleaseDate,
               Readers, Rating, RatingsCount, HasAudiobook, Genres[≤3], Url,
               Availability, JellyfinItemId }          // nullable where the source lacks it
```

| Endpoint | What it does |
|----------|--------------|
| `GET /Cadence/Books/Discover/Trending` | `{ Books: DiscoverBook[] }` — Hardcover `books_trending` of the last 30 days (in trending order), else Open Library `trending/weekly` |
| `GET /Cadence/Books/Discover/PopularNew` | `{ Books }` — Hardcover's most-read books released in the last 60 days, never after today (Hardcover lists announced books); `[]` without a token |
| `GET /Cadence/Books/Discover/Search?q=` | `{ Books }` — Hardcover book search (20), else Open Library `search.json`; blank `q` → `[]` |
| `GET /Cadence/Books/Discover/NewReleases` | `{ Books, Authors }` — the distinct authors of the library's AudioBook items (≤40, alphabetical, roles stripped) looked up on the catalog (Hardcover resolves the author through its search index, then that author's books of the last year), kept when published this year or last (never later), newest year first then title; the author scan is cached process-wide 6 h, the availability is recomputed every call. `Authors` = how many were scanned |
| `GET /Cadence/Books/Discover/Book/{key}` | `DiscoverBook & { Description }` for the detail page (`hc:` → `books_by_pk`; `ol:` → `works/{key}.json` whose description may be a string or `{ value }`, plus the search entry for author, cover and year); 404 when unknown |
| `GET /Cadence/Books/Discover/Status` | `{ State: Ready · Unreachable · NotConfigured · SessionProblem · TransmissionProblem, Message, Hint }` — BookGrab's `/api/status` (5 s timeout) in words: no URL → NotConfigured; no answer → Unreachable; no MyAnonamouse token or a failed keepalive → SessionProblem (with BookGrab's own message and hint); no Transmission → TransmissionProblem. Never 5xx |
| `GET /Cadence/Books/Discover/Editions?title=&author=` | `{ Editions: [{ Id, Title, Author, Narrator, Format, Length, Size, Seeders, TorrentLink }], Error }` — BookGrab `GET /api/search?category=audiobook&lang=en&sort=seeds`, m4b first then most seeded. Any BookGrab failure → 200 with `Editions: []` and `Error` as one sentence naming the cause (`MAM_AUTH` → "BookGrab's MyAnonamouse session isn't valid — <hint>", `MAM_NOT_CONFIGURED` → "BookGrab has no MyAnonamouse token", `MAM_UPSTREAM` → "MyAnonamouse didn't answer", else "BookGrab isn't reachable right now"), BookGrab's own words after an em dash. 400 for a blank title; 404 without a BookGrab URL |
| `POST /Cadence/Books/Discover/Grab` | Body `{ TorrentLink, Title, Author }` → BookGrab `POST /api/grab { torrentUrl, category: "audiobook" }`. Only on BookGrab's `success: true` is the book recorded as being added → `{ Duplicate, Message }`. Any failure → 502 `{ Error: <same sentence>, Code: <BookGrab code or UNREACHABLE>, Hint }` and nothing is recorded. 404 without a BookGrab URL |
| `GET /Cadence/Books/Discover/Community` | `{ Items: [{ Kind: Finished · Reading · Rated · Shelved, ItemId, Title, Author, Readers, UserName, Rating, At, Mine }] }` — **From the community**: what this server's readers are up to, newest first, ≤ 20. Every enabled user's play state over the AudioBook library, grouped into books the way the client groups them (parts sharing a normalized album tag; a loose file alone; the id is the first part): *Finished* = every part played, *Reading* = started but not finished — one item per book with `Readers` = distinct users, `At` = the latest last-played date; *Rated* = one per (user, book) from the rating store (`UserName`, `Rating`, `At` = when rated); *Shelved* = one per (user, book) from the shelf store (`At` = when added), skipped when that user has started the book. `Mine` = the caller is that user or among those readers. Built process-wide every 5 min, `Mine` stamped per caller |
| `GET /Cadence/Config` | …plus `BookDiscover: true` (always — Open Library needs nothing), `BookCommunity: true` (always) and `BookGrab: <bool>` (a BookGrab URL is set; the client hides Add to Cadence otherwise) |

BookGrab has no auth of its own (it is LAN-only), so its URL is a server-side setting that never
reaches a client; every call is proxied. The Hardcover token likewise only ever travels from this
server to api.hardcover.app.

Privacy of the community feed: Jellyfin itself hides other users' play state, so the plugin aggregates
it — the usernames shown are those of this server's own users and are shown only to signed-in users of
the same server (disabled accounts are left out); nothing leaves the server.

The decisions are pure and tested — `CatalogKey`, `HardcoverQueries`, `HardcoverBookParser`,
`HardcoverJson`, `OpenLibraryWorkParser`, `BookCatalogChain`, `AudiobookSnapshot`, `RecentGrabs`,
`BookAvailabilityRule`, `DiscoverBookMapper`, `BookReleaseWindow`, `BookGrabUpstream`,
`BookGrabHealth`, `BookGrabErrorText`, `BookEditionMapper`, `BooksDiscoverService`, `BookGrouping`,
`ReaderProgress`, `CommunityFeed`, `CommunityService` — over the tested HTTP clients `HardcoverCatalog`,
`OpenLibraryCatalog` and `BookGrabClient`; `JellyfinAudiobookLibrary`, `JellyfinReaderStates` and
`BooksDiscoverController` are thin plumbing.

## Storyteller: Whispersync position sync + read-along

[Storyteller](https://gitlab.com/storyteller-platform/storyteller) aligns an ebook with its
audiobook sentence by sentence. With a Storyteller URL configured, this plugin turns that alignment
into two things for Jellyfin audiobooks:

- **Whispersync-style position sync, for every Jellyfin client.** Whenever Jellyfin saves a user's
  playback position on an audiobook (Cadence, the web UI, Finamp — anything), the plugin converts it to
  the sentence being narrated and writes it to Storyteller, so the Storyteller reader opens there. The
  "Sync Storyteller positions" scheduled task (default every 5 min) pulls the other way: a position
  saved by reading becomes the audiobook's resume point. Newer timestamp wins; the plugin never pushes
  back a position it just pulled.
- **Read-along for the Cadence client.** Cadence fetches the book's sentence timeline and the chapter
  text through the plugin and highlights the sentence being narrated karaoke-style; tapping a sentence
  seeks the audio.

### Configuration — the server maintainer sets it up once; users do nothing

| Field | Purpose |
|-------|---------|
| Storyteller URL | Storyteller base URL (e.g. `http://192.168.7.211:8001`). Blank = feature off. |
| Position sync interval (minutes) | How often Storyteller reading positions are pulled into Jellyfin. Default 5. |
| Storyteller admin account | A Storyteller admin's username + password, exchanged once for an admin token. With it stored, **every Jellyfin user with no account gets one created automatically** (`jf-<username>`, reader permissions only) the first time they open a book in Cadence. |
| Users table | One row per Jellyfin user: **Map existing…** (a user who already has a Storyteller account — their password is used once and not stored), **Create account** (provision now instead of on first use), **Show login** (reveal a created account's username/password so you can hand it to the person for reading in Storyteller itself), **Unlink**. |

Nothing is configured per device or per app. Storyteller positions are per Storyteller user, so the
plugin always acts as that user's account, never as the admin — the admin token is used only to create
accounts. Created accounts' passwords are kept in plugin configuration (server-side, admin-only
endpoint) precisely so the admin can pass them on; a mapped account's password is never kept.

### Admin endpoints (Jellyfin administrators only — `RequiresElevation`; API keys qualify)

| Endpoint | What it does |
|----------|--------------|
| `POST\|DELETE /Cadence/Storyteller/Admin/Login` | Store / forget the Storyteller admin login (`{Username, Password}` → `{Connected, Username}`; 401 / 404 no URL / 502) |
| `GET /Cadence/Storyteller/Admin/Users` | `{AdminConnected, AdminUsername, Users:[{JellyfinUserId, JellyfinUsername, Linked, StorytellerUsername, Kind}]}` — never a token |
| `PUT /Cadence/Storyteller/Admin/Users/{userId}` | Map to an existing Storyteller account (`{Username, Password}`; password used once) |
| `POST /Cadence/Storyteller/Admin/Users/{userId}/Provision` | Create the account now → `{Username, Password}` (409 already linked · 412 no admin login) |
| `GET /Cadence/Storyteller/Admin/Users/{userId}/Credentials` | A created account's login (404 for mapped/unlinked) |
| `DELETE /Cadence/Storyteller/Admin/Users/{userId}` | Unlink (the Storyteller account itself is untouched) |

`LinkKind` is one explicit value per link — `mapped` (admin pointed at an existing account) or
`provisioned` (the plugin created it) — and decides what the admin may be shown.

### Endpoints (all authenticated, caller-scoped — no `userId` parameter anywhere)

| Endpoint | What it does |
|----------|--------------|
| `GET /Cadence/Config` | …plus `Storyteller: true` when a URL is configured |
| `GET\|POST\|DELETE /Cadence/Storyteller/Link` | The caller's own link (legacy self-service; Cadence no longer uses it — accounts are admin-managed or auto-created) |
| `GET /Cadence/Storyteller/Books` | Every audiobook's read-along status for the caller: `{ Status: ok · unlinked · unconfigured, Books: [{ ItemId, Status: ready · aligning · unmatched · empty · mismatch }] }`. One Storyteller list read + one Jellyfin enumeration, no timeline builds (an aligned book with no cached timeline reports `ready`); cached 60 s per caller, re-read on the 30 s TTL while a book is aligning |
| `GET /Cadence/Storyteller/Books/{itemId}` | `Status` (`unlinked` · `unmatched` · `aligning` · `mismatch` · `empty` · `ready`), `Parts`, `Chapters`, `Clips` (global seconds ↔ sentence id) |
| `GET /Cadence/Storyteller/Books/{itemId}/Text/{path}` | Streams a chapter/image/css of the aligned publication with the caller's token (Range honoured) |
| `GET\|PUT /Cadence/Storyteller/Books/{itemId}/Position` | The newer of Storyteller's and Jellyfin's position as global seconds; PUT pushes (409 = Storyteller is newer) |

### How the timeline is built

Storyteller serves the aligned book as a Readium Web Publication. The plugin reads its manifest, one
guided-navigation document per chapter (sentence id ↔ audio chunk clip), probes each audio chunk's
length from its MP4 `moov/mvhd` header with small Range requests (no download), and lays the chunks end
to end — the same concatenation Storyteller itself relies on. The result is cached in memory and on
disk (`<cache>/cadence-storyteller/`) per (book, alignment), so a restart doesn't re-probe. If the
aligned audio's total length differs from the Jellyfin book's by more than 3 s the book reports
`mismatch` rather than guessing.

### Security

- No Storyteller token ever leaves the server — not a user's, not the admin's: `/Cadence/Config` only
  carries a boolean, the admin endpoints return usernames and flags, the text proxy attaches the token
  upstream. Generated passwords are revealed only through the admin-only credentials endpoint.
- Everything is scoped to the verified caller (`CallerScope`), so one user can't read another's
  positions or text.
- Chapter text is third-party HTML from the user's own Storyteller; the Cadence client sanitizes it
  before rendering.

## Community book scores

Each audiobook on the Cadence Books list can show its average reader rating — "★ 4.3 · 12k" on the
row, "★ 4.3 · 12,345 ratings on Hardcover" on the book's page. Goodreads has had no public API since
2020, so the scores come from catalogues that do have one:

1. **[Hardcover](https://hardcover.app)** when the admin has pasted a Hardcover API token into the
   dashboard (free account → Settings → Hardcover API → New API Key; read-only scopes are enough).
   Hardcover's terms allow showing aggregate data when it is labelled as Hardcover data — the client
   always names the source next to the score and links it to the book's Hardcover page.
2. **[Open Library](https://openlibrary.org)** otherwise, or when Hardcover has no confident match.
   No key needed; counts are thinner for less popular books.

Jellyfin audiobooks usually carry no ISBN, so books are matched by **title + author**. First the
library title is cleaned of its own noise: a leading track number ("01 Spin"), a trailing " - Author"
or leading "Author's " that names the book's own author, parentheticals ("(Unabridged)"), ", Book N"
tails; the author field keeps only authors — entries tagged editor, translator, contributor,
introduction, narrator, reader and the like are dropped ("Karl Marx, Paul North - editor, Paul
Reitter - translator" → Karl Marx). Then a hit counts only when its normalised title equals the
library title (spelling slack allowed on the WHOLE title only: "Fate"/"Fates", "Workweek"/"Work Week",
a dropped "the"); or equals the part AFTER a ":" subtitle when that part is a book ("The Wheel of
Time: The Eye of the World"); or equals the part BEFORE it when the part after is a blurb or edition
note ("A Novel", "Mistborn, Book 1", "Penguin Classics", "International Edition", "Stories"); or is
the swapped catalogue shape "Series: Title"; or the library title is the hit's own head before a real
subtitle separator — or, for a title ending in "!"/"?", simply the hit's opening ("You're It!" → "You're
It! On Hiding, Seeking, and Being Found"); or the two share a head ("Atomic Habits: Tiny Changes…" vs
"Atomic habits: An Easy & Proven Way…") **and Hardcover says the hit is standalone** — not a
compilation, in no series — so a series page or a sibling can never score a book. On top of that: one
of the library's authors must appear among the hit's authors, and for the looser rules (a longer hit,
a shared head, a loose spelling) the hit's **first-listed** author must be ours ("Blade Runner: A Story
of the Future" lists its novelist first and Philip K. Dick as the source — not his book); the hit
needs **at least one rating** (a record with none never scores; the owner chose thin data over no
data); volume numbers must agree when both sides state one ("Vol. 3"); a hit shorter than the library
title never matches by prefix; a head or tail under six letters never stands alone ("Dune: House
Atreides" never inherits "Dune"); a head that is the author's own name is a compilation ("Albert Camus:
The Plague, The Outsider & More"); and hits that read as commentary, collections, Hardcover-flagged
compilations or split editions — "Summary and Analysis of … by Andy Weir", "Toni Morrison's Beloved",
"Study Guide to …", "Box Set", "(3 of 3)", "A / B / C" — are refused. Live Hardcover searches rank
exactly such commentary above the novels, so each provider is asked by the cleaned title (a bare
"…: Vol. 5" tail is kept so the right volume comes back), then title + author, then (for "Title: Long
Subtitle") the bare head and head + author. A wrong score is worse than none: an unsure book shows
nothing and is listed under "Not found anywhere" on the dashboard. Known limitation: a library title
that IS a bundle's title ("Mistborn" → Open Library's three-book ebundle) cannot be told apart by
title alone.

The **"Refresh community book scores"** scheduled task runs daily (and from the dashboard's
*Refresh scores now* button). It re-reads a matched book weekly, retries an unmatched one daily and a
failed lookup hourly, so a steady library costs a handful of requests a day — and after a plugin
update that changes the matching rules, every unmatched or errored book is re-evaluated on the first
refresh (each verdict records the matcher version that made it), and a book whose title or author tag
changed is re-evaluated at once whatever its state — a retitled book may be a different work. Requests are spaced to
about one per second per provider and a 429 pauses that provider for its `Retry-After` (default
60 s). Verdicts are cached as JSON in `<data>/cadence-config/book-scores.json` — catalogue data, not
plugin configuration.

| Field | Purpose |
|-------|---------|
| Show community book scores in Cadence | On by default. Off hides the feature in every client (`BookScores: false`). |
| Hardcover API token | Optional. Stays on the server; only ever sent to `api.hardcover.app`. |

| Endpoint | What it does |
|----------|--------------|
| `GET /Cadence/Books/Scores` | Any signed-in user. `{ UpdatedAt, Scores: [{ ItemId, Rating, Count, Source: "hardcover" \| "openlibrary", Url, SeriesName, SeriesPosition }] }`, one entry per PART of each matched book (the client looks a book up by its first part). `SeriesName`/`SeriesPosition` come from Hardcover's featured series (`position` may be a decimal such as 2.5; the first of `series_names` with a null position when nothing is featured) and are `null` for Open Library matches — note Jellyfin's JSON serializer drops null fields, so a client must treat an ABSENT `SeriesName`/`SeriesPosition` as null. 404 when the feature is off. |
| `GET /Cadence/Books/Scores/Status` | Admins. `{ LastRun, Running, HardcoverConfigured, Matched, FromHardcover, Unmatched: [titles], Errors: [titles] }` — never the token. |
| `POST /Cadence/Books/Scores/Refresh` | Admins. Starts a refresh in the background: 202 started · 409 already running · 404 feature off. |

## Architecture

[`docs/architecture.md`](docs/architecture.md) has the Mermaid map of the plugin: the Cadence client,
Jellyfin, this plugin, each upstream service (Lidarr, BookGrab, Deezer, Apple Music, Hardcover,
Open Library, Storyteller, Music Grabber), the four scheduled tasks, what each edge carries, and
which class records which metric.

## Metrics (optional)

Off by default, and nothing is collected until the **Jellyfin process** has
`CADENCE_METRICS_ENABLED=true` in its environment (read once at startup — restart Jellyfin after
setting it; in Docker that is an `environment:` entry on the Jellyfin container). With it set:

- `GET /Cadence/Metrics` serves Prometheus text exposition 0.0.4
  (`text/plain; version=0.0.4; charset=utf-8`). **Administrators only** (`RequiresElevation`;
  a Jellyfin API key qualifies). 404 when the variable is unset.
- `GET /Cadence/Config` reports `Telemetry: true`, which is the only thing that makes the
  Cadence client send its usage events.
- `POST /Cadence/Rum` (any signed-in user) takes
  `{ "events": [ { "name": "play_started", "count": 1 } ] }` — at most 50 events per batch (400
  otherwise), 204 when counted, 404 when metrics are off. Only these names are counted, anything
  else is dropped and never becomes a label: `app_launched`, `play_started`, `play_error`,
  `search`, `download_started`, `download_completed`, `request_music`, `request_book`,
  `offline_entered`, `cast_started`, `read_along_opened`. No ids, titles or user names are ever
  recorded.

Prometheus scrapes with a Jellyfin API key (Dashboard → API Keys) in the `MediaBrowser`
authorization scheme:

```yaml
scrape_configs:
  - job_name: cadence-config
    metrics_path: /Cadence/Metrics
    scheme: http
    static_configs:
      - targets: ["10.0.0.14:8096"]
    authorization:
      type: MediaBrowser
      credentials: 'Token="<jellyfin api key>"'
```

Everything is `cadence_`-prefixed and hand-rolled (no NuGet: Jellyfin already loads prometheus-net
and a second copy would clash). Counters end in `_total`, label values are low-cardinality enum
names, histograms use buckets `0.05 0.1 0.25 0.5 1 2.5 5 10 30` seconds:

| Metric | Type | Labels |
|---|---|---|
| `cadence_build_info` | gauge (=1) | `version` |
| `cadence_upstream_requests_total` | counter | `dependency` ∈ lidarr, deezer, bookgrab, hardcover, openlibrary, storyteller, applemusic, musicgrabber, other · `outcome` ∈ ok, client_error, server_error, timeout, network_error |
| `cadence_upstream_request_duration_seconds` | histogram | `dependency` |
| `cadence_task_runs_total` | counter | `task` ∈ deezer_sync, book_scores, playlist_covers, storyteller_sync · `outcome` ∈ ok, error, cancelled |
| `cadence_task_last_success_timestamp_seconds` | gauge | `task` |
| `cadence_task_last_duration_seconds` | gauge | `task` |
| `cadence_deezer_subscriptions` | gauge | `status` ∈ sync, owner_gone, playlist_gone |
| `cadence_deezer_sync_tracks_total` | counter | `result` ∈ matched, missing, grabbed, grab_failed |
| `cadence_deezer_imports_total` | counter | `source` ∈ deezer, applemusic · `outcome` ∈ ok, error |
| `cadence_lidarr_requests_total` | counter | `outcome` ∈ ok, rejected, error |
| `cadence_lidarr_tracked_artists` | gauge | — |
| `cadence_book_grabs_total` | counter | `source` ∈ mam, usenet · `outcome` ∈ queued, failed |
| `cadence_books_in_library` | gauge | — |
| `cadence_storyteller_links` | gauge | `state` ∈ unconfigured, unlinked, linked |
| `cadence_storyteller_position_pushes_total` | counter | `outcome` ∈ throttled, ignore (not a Storyteller book / no timeline), saved, conflict, failed |
| `cadence_score_refreshes_total` | counter | `provider` ∈ hardcover, openlibrary · `outcome` ∈ matched, unmatched, error, throttled |
| `cadence_ratings_total` | gauge | — |
| `cadence_shelf_total` | gauge | — |
| `cadence_shelf_requests_pending` | gauge | — |
| `cadence_book_community_items` | gauge | — |
| `cadence_playlist_covers_generated_total` | counter | — |
| `cadence_client_events_total` | counter | `event` (allowlist above) |

## Install

Add this plugin repository to Jellyfin (**Dashboard → Plugins → Repositories → +**):

```
https://github.com/johnpc/jellyfin-plugin-cadence-config/releases/latest/download/manifest.json
```

Then install **CadenceConfig** from the catalog and restart Jellyfin. (The manifest
is published as a release asset that accumulates every version, so Jellyfin always
sees the newest release — the repo's branch protection blocks committing it to
`main`, so the release asset is the source of truth.)

## Development

```bash
dotnet build --configuration Release /p:TreatWarningsAsErrors=true   # strict build
dotnet format jellyfin-plugin-cadence-config.sln                     # format
dotnet test  Jellyfin.Plugin.CadenceConfig.Tests/...                 # unit tests (≥80% coverage)
bash scripts/check-crap.sh coverage/coverage.json                    # CRAP ≤15
bash scripts/check-line-count.sh 250                                 # ≤250 lines/file
```

The forward/refuse decision for the Lidarr proxy lives in the pure, fully unit-tested
`LidarrProxyPlan` / `LidarrProxyPolicy` / `LidarrUpstream`; the controllers are thin HTTP plumbing.
The Storyteller bridge follows the same shape: `OverlayTimeline`, `PositionConverter`, `BookMatcher`,
`Mp4Duration`, `PushThrottle`, `SyncDecision` and friends are pure and tested; `JellyfinBooks`, the
controllers, the hosted `PositionBridge` and the scheduled task are thin plumbing.

## Testing policy: no ignored failures

There is no such thing as a flaky test. A failing test is a bug — in the test, in the code, or in the
environment — and the only acceptable response is to find the cause and fix it. Concretely: no retry
wrappers in CI, no re-running a red job until it goes green, no skipped or quarantined tests, no
timeouts or sleeps added "to calm things down". If the cause is environmental (a NuGet outage, a
Jellyfin ABI change), fix the environment and make the pipeline fail fast with the real error.
`AGENTS.md` carries the same rule for coding agents.
