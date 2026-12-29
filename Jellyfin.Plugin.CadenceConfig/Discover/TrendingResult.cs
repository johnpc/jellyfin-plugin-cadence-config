using System.Collections.Generic;

namespace Jellyfin.Plugin.CadenceConfig.Discover
{
    /// <summary><c>GET /Cadence/Discover/Trending</c>: Deezer's charted artists and albums, decorated.</summary>
    public sealed class TrendingResult
    {
        /// <summary>Gets or sets the charted artists (empty when Deezer failed).</summary>
        public IReadOnlyList<DiscoverArtist> Artists { get; set; } = new List<DiscoverArtist>();

        /// <summary>Gets or sets the charted albums (empty when Deezer failed).</summary>
        public IReadOnlyList<DiscoverAlbum> Albums { get; set; } = new List<DiscoverAlbum>();
    }
}
