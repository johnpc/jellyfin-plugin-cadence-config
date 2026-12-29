using System.Text.Json.Serialization;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>The last MyAnonamouse session keepalive as BookGrab's <c>/api/status</c> reports it.</summary>
    public sealed class BookGrabKeepalive
    {
        /// <summary>Gets or sets a value indicating whether the keepalive succeeded.</summary>
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        /// <summary>Gets or sets BookGrab's message about it.</summary>
        [JsonPropertyName("message")]
        public string? Message { get; set; }

        /// <summary>Gets or sets BookGrab's hint for the admin, or null.</summary>
        [JsonPropertyName("hint")]
        public string? Hint { get; set; }
    }
}
