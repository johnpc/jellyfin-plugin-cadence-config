using System.Text.Json.Serialization;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>BookGrab's <c>GET /api/status</c> body (camelCase): readiness and configuration, never secrets.</summary>
    public sealed class BookGrabStatusResponse
    {
        /// <summary>Gets or sets a value indicating whether BookGrab reports itself up.</summary>
        [JsonPropertyName("ok")]
        public bool Ok { get; set; }

        /// <summary>Gets or sets a value indicating whether a MyAnonamouse token is configured.</summary>
        [JsonPropertyName("mamTokenConfigured")]
        public bool MamTokenConfigured { get; set; }

        /// <summary>Gets or sets a value indicating whether Transmission is configured.</summary>
        [JsonPropertyName("transmissionConfigured")]
        public bool TransmissionConfigured { get; set; }

        /// <summary>Gets or sets the last MyAnonamouse keepalive, or null when none ran yet.</summary>
        [JsonPropertyName("keepalive")]
        public BookGrabKeepalive? Keepalive { get; set; }
    }
}
