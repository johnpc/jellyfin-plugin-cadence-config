using System;
using System.Text.Json.Serialization;
using Jellyfin.Plugin.CadenceConfig.Deezer;

namespace Jellyfin.Plugin.CadenceConfig.Grab
{
    /// <summary>The album a track is from, as its playlist's service states it.</summary>
    /// <param name="Name">The album title.</param>
    /// <param name="Artist">The album artist.</param>
    /// <param name="Year">The four-digit release year.</param>
    /// <param name="TrackNumber">The track's position on its disc.</param>
    /// <param name="DiscNumber">The disc it is on.</param>
    /// <param name="ArtworkUrl">The album cover.</param>
    public sealed record StatedAlbum(
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("artist")] string Artist,
        [property: JsonPropertyName("year")] string? Year,
        [property: JsonPropertyName("track_number")] int? TrackNumber,
        [property: JsonPropertyName("disc_number")] int? DiscNumber,
        [property: JsonPropertyName("artwork_url")] string? ArtworkUrl)
    {
        /// <summary>
        /// The album of a track, or null unless both its title and artist are known (Deezer playlists give no
        /// album artist, and half an album is worse than letting the grabber look it up).
        /// </summary>
        /// <param name="track">The track.</param>
        /// <returns>The album, or null.</returns>
        public static StatedAlbum? From(DeezerTrack track)
        {
            ArgumentNullException.ThrowIfNull(track);
            var album = track.Album;
            if (string.IsNullOrWhiteSpace(album?.Title) || string.IsNullOrWhiteSpace(album.Artist))
            {
                return null;
            }

            return new StatedAlbum(
                album.Title,
                album.Artist,
                album.Year,
                track.TrackPosition > 0 ? track.TrackPosition : null,
                track.DiscNumber > 0 ? track.DiscNumber : null,
                album.CoverXl);
        }
    }
}
