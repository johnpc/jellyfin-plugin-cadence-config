using System.Collections.Generic;

namespace Jellyfin.Plugin.CadenceConfig.Discover
{
    /// <summary><c>GET /Cadence/Discover/NewReleases</c>: recent releases from the artists the caller likes.</summary>
    public sealed class NewReleasesResult
    {
        /// <summary>Gets or sets the releases of the last 90 days, newest first.</summary>
        public IReadOnlyList<DiscoverAlbum> Albums { get; set; } = new List<DiscoverAlbum>();

        /// <summary>Gets or sets how many favorite artists were scanned (0 = the caller likes none yet).</summary>
        public int FollowedArtists { get; set; }
    }
}
