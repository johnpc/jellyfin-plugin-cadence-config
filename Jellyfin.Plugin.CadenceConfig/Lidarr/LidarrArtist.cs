using System.Text.Json.Serialization;

namespace Jellyfin.Plugin.CadenceConfig.Lidarr
{
    /// <summary>The one field of a Lidarr v1 artist resource Discover reads: the tracked artist's name.</summary>
    public sealed class LidarrArtist
    {
        /// <summary>Gets or sets the artist name as Lidarr tracks it.</summary>
        [JsonPropertyName("artistName")]
        public string? ArtistName { get; set; }
    }
}
