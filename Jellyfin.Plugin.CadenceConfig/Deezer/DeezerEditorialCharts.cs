using System.Text.Json.Serialization;

namespace Jellyfin.Plugin.CadenceConfig.Deezer
{
    /// <summary>
    /// The part of <c>editorial/0/charts</c> Discover uses: the editorial playlist shelf. The tracks,
    /// albums and artists sections are ignored (the chart endpoints serve those).
    /// </summary>
    public sealed class DeezerEditorialCharts
    {
        /// <summary>Gets or sets the editorial playlists.</summary>
        [JsonPropertyName("playlists")]
        public DeezerDataList<DeezerCatalogPlaylist>? Playlists { get; set; }

        /// <summary>Gets or sets the API error, when the request failed.</summary>
        [JsonPropertyName("error")]
        public DeezerError? Error { get; set; }
    }
}
