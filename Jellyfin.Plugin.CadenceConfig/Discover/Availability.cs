using System.Text.Json.Serialization;

namespace Jellyfin.Plugin.CadenceConfig.Discover
{
    /// <summary>
    /// Where something Discover shows stands relative to Cadence (the server's catalog). One value,
    /// computed server-side, so every client says the same thing. Serialized by name.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum Availability
    {
        /// <summary>Cadence has it: a MusicArtist with that name, or a MusicAlbum of that title by that artist.</summary>
        OnCadence,

        /// <summary>Cadence does not have it and nothing is fetching it.</summary>
        NotOnCadence,

        /// <summary>Not on Cadence yet, but Lidarr already tracks the artist — it is on its way.</summary>
        BeingAdded,
    }
}
