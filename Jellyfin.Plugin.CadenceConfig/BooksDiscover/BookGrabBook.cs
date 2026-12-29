using System.Text.Json.Serialization;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>One listing as BookGrab's <c>GET /api/search</c> returns it (camelCase JSON).</summary>
    public sealed class BookGrabBook
    {
        /// <summary>Gets or sets the listing id.</summary>
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        /// <summary>Gets or sets the title.</summary>
        [JsonPropertyName("title")]
        public string? Title { get; set; }

        /// <summary>Gets or sets the author.</summary>
        [JsonPropertyName("author")]
        public string? Author { get; set; }

        /// <summary>Gets or sets the narrator (audiobooks only).</summary>
        [JsonPropertyName("narrator")]
        public string? Narrator { get; set; }

        /// <summary>Gets or sets the file format, e.g. <c>m4b</c>.</summary>
        [JsonPropertyName("format")]
        public string? Format { get; set; }

        /// <summary>Gets or sets the running time when BookGrab parsed one.</summary>
        [JsonPropertyName("length")]
        public string? Length { get; set; }

        /// <summary>Gets or sets the human-readable size.</summary>
        [JsonPropertyName("size")]
        public string? Size { get; set; }

        /// <summary>Gets or sets the seeder count.</summary>
        [JsonPropertyName("seeders")]
        public int Seeders { get; set; }

        /// <summary>Gets or sets the torrent download link.</summary>
        [JsonPropertyName("torrentLink")]
        public string? TorrentLink { get; set; }
    }
}
