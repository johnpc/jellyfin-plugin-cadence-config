using System.Globalization;
using Jellyfin.Plugin.CadenceConfig.Deezer;

namespace Jellyfin.Plugin.CadenceConfig.Discover
{
    /// <summary>
    /// Turns Deezer's chart/discography entries into Discover cards: looks the artist and album up on
    /// Cadence, asks the Lidarr index about the artist, and lets <see cref="AvailabilityRule"/> decide.
    /// Pure over its inputs so every decoration is unit-tested.
    /// </summary>
    public static class DiscoverDecorator
    {
        /// <summary>Decorates a Deezer artist.</summary>
        /// <param name="artist">The Deezer artist.</param>
        /// <param name="catalog">What Cadence has.</param>
        /// <param name="lidarr">What Lidarr tracks.</param>
        /// <returns>The card.</returns>
        public static DiscoverArtist Artist(DeezerCatalogArtist artist, CatalogSnapshot catalog, LidarrArtistIndex lidarr)
        {
            var jellyfinId = catalog.FindArtist(artist.Name);
            return new DiscoverArtist
            {
                DeezerId = artist.Id.ToString(CultureInfo.InvariantCulture),
                Name = artist.Name ?? string.Empty,
                Picture = artist.PictureMedium,
                Availability = AvailabilityRule.Resolve(jellyfinId, lidarr.Tracking(artist.Name)),
                JellyfinArtistId = jellyfinId,
            };
        }

        /// <summary>Decorates a Deezer album. A discography entry carries no artist, so the caller names it.</summary>
        /// <param name="album">The Deezer album.</param>
        /// <param name="artistName">The artist when the entry lacks one (a discography listing).</param>
        /// <param name="catalog">What Cadence has.</param>
        /// <param name="lidarr">What Lidarr tracks.</param>
        /// <returns>The card.</returns>
        public static DiscoverAlbum Album(DeezerCatalogAlbum album, string? artistName, CatalogSnapshot catalog, LidarrArtistIndex lidarr)
        {
            var artist = album.Artist?.Name ?? artistName ?? string.Empty;
            var albumId = catalog.FindAlbum(album.Title, artist);
            return new DiscoverAlbum
            {
                DeezerId = album.Id.ToString(CultureInfo.InvariantCulture),
                Title = album.Title ?? string.Empty,
                Artist = artist,
                Cover = album.CoverMedium,
                ReleaseDate = ReleaseWindow.Normalize(album.ReleaseDate),
                Availability = AvailabilityRule.Resolve(albumId, lidarr.Tracking(artist)),
                JellyfinAlbumId = albumId,
                JellyfinArtistId = catalog.FindArtist(artist),
            };
        }
    }
}
