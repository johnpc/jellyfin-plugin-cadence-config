namespace Jellyfin.Plugin.CadenceConfig.Discover
{
    /// <summary>A Deezer album, decorated with where it (and its artist) stands on Cadence.</summary>
    public sealed class DiscoverAlbum
    {
        /// <summary>Gets or sets Deezer's album id.</summary>
        public string DeezerId { get; set; } = string.Empty;

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the artist name.</summary>
        public string Artist { get; set; } = string.Empty;

        /// <summary>Gets or sets the 250px cover URL, or null.</summary>
        public string? Cover { get; set; }

        /// <summary>Gets or sets the release date as <c>yyyy-MM-dd</c>, or null when Deezer has none.</summary>
        public string? ReleaseDate { get; set; }

        /// <summary>Gets or sets where the album stands on Cadence.</summary>
        public Availability Availability { get; set; }

        /// <summary>Gets or sets the Jellyfin MusicAlbum id when on Cadence, else null.</summary>
        public string? JellyfinAlbumId { get; set; }

        /// <summary>Gets or sets the Jellyfin MusicArtist id when the artist is on Cadence, else null.</summary>
        public string? JellyfinArtistId { get; set; }
    }
}
