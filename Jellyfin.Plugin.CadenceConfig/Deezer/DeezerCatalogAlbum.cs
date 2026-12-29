using System.Text.Json.Serialization;

namespace Jellyfin.Plugin.CadenceConfig.Deezer
{
    /// <summary>
    /// An album as Deezer lists it in charts and an artist's discography. The chart form carries the
    /// <see cref="Artist"/>; the discography form does not (the artist is the one asked for).
    /// </summary>
    public sealed class DeezerCatalogAlbum
    {
        /// <summary>Gets or sets Deezer's album id.</summary>
        [JsonPropertyName("id")]
        public long Id { get; set; }

        /// <summary>Gets or sets the album title.</summary>
        [JsonPropertyName("title")]
        public string? Title { get; set; }

        /// <summary>Gets or sets the 250px cover URL.</summary>
        [JsonPropertyName("cover_medium")]
        public string? CoverMedium { get; set; }

        /// <summary>Gets or sets the release date as Deezer writes it (<c>yyyy-MM-dd</c>).</summary>
        [JsonPropertyName("release_date")]
        public string? ReleaseDate { get; set; }

        /// <summary>Gets or sets the record type: <c>album</c>, <c>ep</c>, <c>single</c>, <c>compilation</c>, and so on.</summary>
        [JsonPropertyName("record_type")]
        public string? RecordType { get; set; }

        /// <summary>Gets or sets the album's artist (absent in a discography listing).</summary>
        [JsonPropertyName("artist")]
        public DeezerCatalogArtist? Artist { get; set; }
    }
}
