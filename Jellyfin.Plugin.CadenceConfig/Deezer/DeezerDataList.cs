using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Jellyfin.Plugin.CadenceConfig.Deezer
{
    /// <summary>
    /// Deezer's list envelope: <c>{"data":[…]}</c> on success, <c>{"error":{…}}</c> (with HTTP 200) when
    /// the request was rejected or rate-limited.
    /// </summary>
    /// <typeparam name="T">The element type.</typeparam>
    public sealed class DeezerDataList<T>
    {
        /// <summary>Gets or sets the items (null when the envelope is an error).</summary>
        [JsonPropertyName("data")]
        public IReadOnlyList<T>? Data { get; set; }

        /// <summary>Gets or sets the API error, when the request failed.</summary>
        [JsonPropertyName("error")]
        public DeezerError? Error { get; set; }
    }
}
