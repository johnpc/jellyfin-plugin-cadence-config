namespace Jellyfin.Plugin.CadenceConfig.Discover
{
    /// <summary>A Deezer artist, decorated with where it stands on Cadence.</summary>
    public sealed class DiscoverArtist
    {
        /// <summary>Gets or sets Deezer's artist id.</summary>
        public string DeezerId { get; set; } = string.Empty;

        /// <summary>Gets or sets the name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the 250px picture URL, or null.</summary>
        public string? Picture { get; set; }

        /// <summary>Gets or sets where the artist stands on Cadence.</summary>
        public Availability Availability { get; set; }

        /// <summary>Gets or sets the Jellyfin MusicArtist id when on Cadence, else null.</summary>
        public string? JellyfinArtistId { get; set; }
    }
}
