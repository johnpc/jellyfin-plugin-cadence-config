namespace Jellyfin.Plugin.CadenceConfig.Discover
{
    /// <summary>A Deezer playlist on the Discover shelf, with whether the caller already follows it.</summary>
    public sealed class DiscoverPlaylist
    {
        /// <summary>Gets or sets Deezer's playlist id.</summary>
        public string DeezerId { get; set; } = string.Empty;

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the 250px cover URL, or null.</summary>
        public string? Picture { get; set; }

        /// <summary>Gets or sets the track count.</summary>
        public int TrackCount { get; set; }

        /// <summary>Gets or sets the creator's display name, or null.</summary>
        public string? Creator { get; set; }

        /// <summary>Gets or sets a value indicating whether the caller follows it (a subscription exists).</summary>
        public bool Following { get; set; }

        /// <summary>Gets or sets the mirrored Jellyfin playlist id (32 hex digits) when following, else null.</summary>
        public string? JellyfinPlaylistId { get; set; }
    }
}
