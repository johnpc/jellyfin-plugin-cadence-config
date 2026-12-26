using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.CadenceConfig.Deezer;

namespace Jellyfin.Plugin.CadenceConfig.AppleMusic
{
    /// <summary>Reads a public Apple Music playlist into the track shape the import matches on.</summary>
    public sealed class AppleMusicPlaylistClient
    {
        private const int MaxPages = 40;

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
            var body = await _api.GetCatalogAsync($"playlists/{id}?include[songs]=artists", cancellationToken).ConfigureAwait(false);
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

            var tracks = new List<DeezerTrack>();
            var next = AddPage(firstPage, tracks);
            for (var page = 1; page < MaxPages && next != null; page++)
            {
                var more = await _api.GetAsync($"{next}&include=artists", cancellationToken).ConfigureAwait(false);
                if (more == null)
                {
                    return null;
                }

                using var moreDocument = JsonDocument.Parse(more);
                next = AddPage(moreDocument.RootElement, tracks);
            }

            return new DeezerImport(Text(Child(playlist, "attributes"), "name") ?? $"Apple Music playlist {id}", tracks);
        }

        private static string? AddPage(JsonElement page, List<DeezerTrack> tracks)
        {
            if (Child(page, "data") is { ValueKind: JsonValueKind.Array } data)
            {
                foreach (var song in data.EnumerateArray())
                {
                    tracks.Add(ToTrack(song));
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
                Album = new DeezerAlbum { Title = Text(attributes, "albumName") },
            };
        }

        private static JsonElement? Child(JsonElement? parent, string name) =>
            parent is { ValueKind: JsonValueKind.Object } element && element.TryGetProperty(name, out var child) ? child : null;

        private static JsonElement? Child(JsonElement? parent, int index) =>
            parent is { ValueKind: JsonValueKind.Array } element && element.GetArrayLength() > index ? element[index] : null;

        private static string? Text(JsonElement? parent, string name) =>
            Child(parent, name) is { ValueKind: JsonValueKind.String } value ? value.GetString() : null;
    }
}
