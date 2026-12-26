using System.Text.Json.Serialization;

namespace Jellyfin.Plugin.CadenceConfig.Deezer
{
    /// <summary>A single Deezer track — just the fields needed to match against Jellyfin.</summary>
    public sealed class DeezerTrack
    {
        /// <summary>Gets or sets Deezer's track id — how a sync tells a track new to the playlist from one it has seen.</summary>
        [JsonPropertyName("id")]
        public long Id { get; set; }

        /// <summary>Gets or sets the track title.</summary>
        [JsonPropertyName("title")]
        public string? Title { get; set; }

        /// <summary>Gets or sets Deezer's short title — the title without its "(feat. …)" / "(From …)" suffix, a cheaper match key.</summary>
        [JsonPropertyName("title_short")]
        public string? TitleShort { get; set; }

        /// <summary>Gets or sets the track's artist.</summary>
        [JsonPropertyName("artist")]
        public DeezerArtist? Artist { get; set; }

        /// <summary>Gets or sets the track's album (title + cover art), for tagging a grabbed file.</summary>
        [JsonPropertyName("album")]
        public DeezerAlbum? Album { get; set; }

        /// <summary>Gets or sets the track's position within its album (1-based), for the track-number tag.</summary>
        [JsonPropertyName("track_position")]
        public int TrackPosition { get; set; }

        /// <summary>Gets or sets the disc the track is on.</summary>
        [JsonPropertyName("disk_number")]
        public int DiscNumber { get; set; }

        /// <summary>Gets or sets the track's length in seconds, which tells one version of a song from another.</summary>
        [JsonPropertyName("duration")]
        public double DurationSeconds { get; set; }
    }
}
