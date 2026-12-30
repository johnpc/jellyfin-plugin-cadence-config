using System.Text.Json.Serialization;

namespace Jellyfin.Plugin.CadenceConfig.Deezer
{
    /// <summary>
    /// A playlist as Deezer lists it in charts, editorial shelves and search results — the summary
    /// fields the Discover shelf shows, not the tracks (<see cref="DeezerPlaylist"/> carries those).
    /// </summary>
    public sealed class DeezerCatalogPlaylist
    {
        /// <summary>Gets or sets Deezer's playlist id.</summary>
        [JsonPropertyName("id")]
        public long Id { get; set; }

        /// <summary>Gets or sets Deezer's error envelope when the id names no public playlist.</summary>
        [JsonPropertyName("error")]
        public DeezerError? Error { get; set; }

        /// <summary>Gets or sets the playlist title.</summary>
        [JsonPropertyName("title")]
        public string? Title { get; set; }

        /// <summary>Gets or sets the 250px cover URL.</summary>
        [JsonPropertyName("picture_medium")]
        public string? PictureMedium { get; set; }

        /// <summary>Gets or sets the track count.</summary>
        [JsonPropertyName("nb_tracks")]
        public int NbTracks { get; set; }

        /// <summary>Gets or sets the creator.</summary>
        [JsonPropertyName("user")]
        public DeezerUser? User { get; set; }
    }
}
