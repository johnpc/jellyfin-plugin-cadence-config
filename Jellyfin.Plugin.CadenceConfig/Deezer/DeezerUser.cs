using System.Text.Json.Serialization;

namespace Jellyfin.Plugin.CadenceConfig.Deezer
{
    /// <summary>The Deezer user who created a playlist (display name only).</summary>
    public sealed class DeezerUser
    {
        /// <summary>Gets or sets the user's display name.</summary>
        [JsonPropertyName("name")]
        public string? Name { get; set; }
    }
}
