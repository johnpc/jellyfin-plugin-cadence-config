using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using Jellyfin.Plugin.CadenceConfig.Deezer;

namespace Jellyfin.Plugin.CadenceConfig.Grab
{
    /// <summary>
    /// The body of Music Grabber's <c>POST /api/bulk-import-async</c>. Besides the "Artist - Title" lines it
    /// carries what the playlist's service already knows about each track, keyed by its line, so the grabber
    /// looks for the right version and does not have to guess the album. Servers that predate a field ignore it.
    /// </summary>
    public sealed class BulkImportRequest
    {
        private BulkImportRequest(IReadOnlyDictionary<string, DeezerTrack> tracks)
        {
            Songs = string.Join('\n', tracks.Keys);
            PlaylistDurations = tracks.Where(t => t.Value.DurationSeconds > 0).ToDictionary(t => t.Key, t => t.Value.DurationSeconds);
            TrackAlbums = tracks
                .Select(t => (Line: t.Key, Album: StatedAlbum.From(t.Value)))
                .Where(t => t.Album != null)
                .ToDictionary(t => t.Line, t => t.Album!);
            Count = tracks.Count;
        }

        /// <summary>Gets the lines, one per track.</summary>
        [JsonPropertyName("songs")]
        public string Songs { get; }

        /// <summary>Gets each line's exact length in seconds, where known.</summary>
        [JsonPropertyName("playlist_durations")]
        public IReadOnlyDictionary<string, double> PlaylistDurations { get; }

        /// <summary>Gets each line's album, where the service states it in full.</summary>
        [JsonPropertyName("track_albums")]
        public IReadOnlyDictionary<string, StatedAlbum> TrackAlbums { get; }

        /// <summary>Gets a value indicating whether the grabber should make a playlist (Jellyfin has its own).</summary>
        [JsonPropertyName("create_playlist")]
        public bool CreatePlaylist => false;

        /// <summary>Gets which sources to search.</summary>
        [JsonPropertyName("preferred_sources")]
        public string PreferredSources => "all";

        /// <summary>Gets how many tracks the request carries.</summary>
        [JsonIgnore]
        public int Count { get; }

        /// <summary>Builds the request for a set of tracks; those without an artist or title are left out.</summary>
        /// <param name="tracks">The missing tracks.</param>
        /// <returns>The request.</returns>
        public static BulkImportRequest For(IEnumerable<DeezerTrack> tracks) => new(BulkImportLines.Build(tracks));
    }
}
