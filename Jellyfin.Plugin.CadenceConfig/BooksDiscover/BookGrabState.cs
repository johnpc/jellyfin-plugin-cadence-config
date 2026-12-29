using System.Text.Json.Serialization;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>Whether book requests work right now, as <c>GET /Cadence/Books/Discover/Status</c> reports it. Serialized by name.</summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum BookGrabState
    {
        /// <summary>BookGrab is up, has a MyAnonamouse session and a Transmission to download with.</summary>
        Ready,

        /// <summary>BookGrab did not answer <c>/api/status</c> (network, timeout, non-JSON, non-200).</summary>
        Unreachable,

        /// <summary>No BookGrab URL is set on this server; book requests are not a feature here.</summary>
        NotConfigured,

        /// <summary>BookGrab is up but its MyAnonamouse session is missing or its last keepalive failed (the usual failure — the admin must fix the token).</summary>
        SessionProblem,

        /// <summary>BookGrab is up but has no Transmission configured, so nothing could download.</summary>
        TransmissionProblem,
    }
}
