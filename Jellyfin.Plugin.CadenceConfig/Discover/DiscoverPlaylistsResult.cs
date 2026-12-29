using System.Collections.Generic;

namespace Jellyfin.Plugin.CadenceConfig.Discover
{
    /// <summary><c>GET /Cadence/Discover/Playlists</c>: the shelf or the search hits.</summary>
    public sealed class DiscoverPlaylistsResult
    {
        /// <summary>Gets or sets the playlists (empty when Deezer failed).</summary>
        public IReadOnlyList<DiscoverPlaylist> Items { get; set; } = new List<DiscoverPlaylist>();
    }
}
