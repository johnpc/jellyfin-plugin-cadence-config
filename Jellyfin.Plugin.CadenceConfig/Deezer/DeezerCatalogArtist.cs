using System.Text.Json.Serialization;

namespace Jellyfin.Plugin.CadenceConfig.Deezer
{
    /// <summary>An artist as Deezer lists it in charts and search results (id, name, picture).</summary>
    public sealed class DeezerCatalogArtist
    {
        /// <summary>Gets or sets Deezer's artist id.</summary>
        [JsonPropertyName("id")]
        public long Id { get; set; }

        /// <summary>Gets or sets the artist name.</summary>
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        /// <summary>Gets or sets the 250px picture URL.</summary>
        [JsonPropertyName("picture_medium")]
        public string? PictureMedium { get; set; }
    }
}
