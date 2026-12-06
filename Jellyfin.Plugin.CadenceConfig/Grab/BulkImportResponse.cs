using System.Text.Json.Serialization;

namespace Jellyfin.Plugin.CadenceConfig.Grab
{
    /// <summary>What Music Grabber answers to <c>POST /api/bulk-import-async</c>.</summary>
    public sealed class BulkImportResponse
    {
        /// <summary>Gets or sets the import id.</summary>
        [JsonPropertyName("import_id")]
        public string? ImportId { get; set; }

        /// <summary>Gets or sets how many lines the grabber accepted as tracks.</summary>
        [JsonPropertyName("total_tracks")]
        public int TotalTracks { get; set; }
    }
}
