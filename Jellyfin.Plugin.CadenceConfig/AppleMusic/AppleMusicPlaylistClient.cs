using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.CadenceConfig.Deezer;

namespace Jellyfin.Plugin.CadenceConfig.AppleMusic
{
    /// <summary>Reads a public Apple Music playlist into the track shape the import matches on.</summary>
    public sealed class AppleMusicPlaylistClient
    {
        private const int MaxPages = 40;
        private const int SongsPerLookup = 100;

        private static readonly Regex ReleaseType = new(
            " - (?:Single|EP)$",
            RegexOptions.CultureInvariant | RegexOptions.Compiled);

        private readonly AppleMusicApi _api;

        /// <summary>Initializes a new instance of the <see cref="AppleMusicPlaylistClient"/> class.</summary>
        /// <param name="api">The Apple Music API.</param>
        public AppleMusicPlaylistClient(AppleMusicApi api)
        {
            _api = api;
        }

        /// <summary>
        /// Fetches a playlist's title and all its tracks. A page that cannot be read fails the whole fetch:
        /// a sync that saw half a playlist would later treat the other half as newly added.
        /// </summary>
        /// <param name="id">The catalog playlist id.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The playlist, or null when it could not be read in full.</returns>
        public async Task<DeezerImport?> FetchPlaylistAsync(string id, CancellationToken cancellationToken)
        {
            var body = await _api.GetCatalogAsync($"playlists/{id}", cancellationToken).ConfigureAwait(false);
            if (body == null)
            {
                return null;
            }

            using var document = JsonDocument.Parse(body);
            if (Child(Child(document.RootElement, "data"), 0) is not { } playlist
                || Child(Child(playlist, "relationships"), "tracks") is not { } firstPage)
            {
                return null;
            }

            var songs = new List<JsonElement>();
            var next = AddPage(firstPage, songs);
            for (var page = 1; page < MaxPages && next != null; page++)
            {
                var more = await _api.GetAsync(next, cancellationToken).ConfigureAwait(false);
                if (more == null)
                {
                    return null;
                }

                using var moreDocument = JsonDocument.Parse(more);
                next = AddPage(moreDocument.RootElement, songs);
            }

            var tracks = await WithDetailsAsync(songs, cancellationToken).ConfigureAwait(false);
            if (tracks == null)
            {
                return null;
            }

            return new DeezerImport(Text(Child(playlist, "attributes"), "name") ?? $"Apple Music playlist {id}", tracks);
        }

        private static string? AddPage(JsonElement page, List<JsonElement> songs)
        {
            if (Child(page, "data") is { ValueKind: JsonValueKind.Array } data)
            {
                foreach (var song in data.EnumerateArray())
                {
                    songs.Add(song.Clone());
                }
            }

            return Text(page, "next");
        }

        private static DeezerTrack ToTrack(JsonElement song)
        {
            var attributes = Child(song, "attributes");

            // Apple's artistName joins every performer ("Offset, Quavo & Loe Shimmy"). Missing tracks are
            // downloaded and tagged with this name, so use the first artist it lists, which is the lead.
            var lead = Child(Child(Child(Child(song, "relationships"), "artists"), "data"), 0);
            return new DeezerTrack
            {
                Id = long.TryParse(Text(song, "id"), NumberStyles.None, CultureInfo.InvariantCulture, out var id) ? id : 0,
                Title = Text(attributes, "name"),
                Artist = new DeezerArtist { Name = Text(Child(lead, "attributes"), "name") ?? Text(attributes, "artistName") },
                Album = ToAlbum(song, attributes),
                TrackPosition = Number(attributes, "trackNumber"),
                DiscNumber = Number(attributes, "discNumber"),
                DurationSeconds = Number(attributes, "durationInMillis") / 1000d,
            };
        }

        private static DeezerAlbum ToAlbum(JsonElement song, JsonElement? attributes)
        {
            var album = Child(Child(Child(Child(Child(song, "relationships"), "albums"), "data"), 0), "attributes");
            var name = Text(attributes, "albumName") ?? string.Empty;
            var released = Text(album, "releaseDate");
            return new DeezerAlbum
            {
                // Apple marks the release type in the title; it is not part of the name.
                Title = ReleaseType.Replace(name, string.Empty),
                Artist = Text(album, "artistName"),
                Year = released?.Length >= 4 ? released[..4] : null,
                CoverXl = Text(Child(attributes, "artwork"), "url")?.Replace("{w}x{h}", "1000x1000", StringComparison.Ordinal),
            };
        }

        private static JsonElement? Child(JsonElement? parent, string name) =>
            parent is { ValueKind: JsonValueKind.Object } element && element.TryGetProperty(name, out var child) ? child : null;

        private static JsonElement? Child(JsonElement? parent, int index) =>
            parent is { ValueKind: JsonValueKind.Array } element && element.GetArrayLength() > index ? element[index] : null;

        private static int Number(JsonElement? parent, string name) =>
            Child(parent, name) is { ValueKind: JsonValueKind.Number } value && value.TryGetInt32(out var number) ? number : 0;

        private static string? Text(JsonElement? parent, string name) =>
            Child(parent, name) is { ValueKind: JsonValueKind.String } value ? value.GetString() : null;

        /// <summary>
        /// Turns the songs into tracks with their lead artist and album. Those come from a lookup by id: asked
        /// to include them in a long playlist's own pages, Apple times out. An entry the lookup does not return
        /// (a music video) keeps what the playlist said about it.
        /// </summary>
        private async Task<List<DeezerTrack>?> WithDetailsAsync(List<JsonElement> songs, CancellationToken cancellationToken)
        {
            var tracks = new List<DeezerTrack>(songs.Count);
            foreach (var batch in songs.Chunk(SongsPerLookup))
            {
                var ids = string.Join(',', batch.Select(song => Text(song, "id")));
                var body = await _api.GetCatalogAsync($"songs?ids={ids}&include=artists,albums", cancellationToken).ConfigureAwait(false);
                if (body == null)
                {
                    return null;
                }

                using var document = JsonDocument.Parse(body);
                var detailed = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
                if (Child(document.RootElement, "data") is { ValueKind: JsonValueKind.Array } found)
                {
                    foreach (var song in found.EnumerateArray())
                    {
                        detailed[Text(song, "id") ?? string.Empty] = song;
                    }
                }

                tracks.AddRange(batch.Select(song => ToTrack(detailed.GetValueOrDefault(Text(song, "id") ?? string.Empty, song))));
            }

            return tracks;
        }
    }
}
