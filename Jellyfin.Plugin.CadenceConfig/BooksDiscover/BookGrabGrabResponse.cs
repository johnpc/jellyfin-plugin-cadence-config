using System.Text.Json.Serialization;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>BookGrab's <c>POST /api/grab</c> success body: <c>{ success, message, duplicate }</c>.</summary>
    public sealed class BookGrabGrabResponse
    {
        /// <summary>Gets or sets a value indicating whether BookGrab accepted the grab.</summary>
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        /// <summary>Gets or sets BookGrab's message.</summary>
        [JsonPropertyName("message")]
        public string? Message { get; set; }

        /// <summary>Gets or sets a value indicating whether Transmission already had the torrent.</summary>
        [JsonPropertyName("duplicate")]
        public bool Duplicate { get; set; }
    }
}
