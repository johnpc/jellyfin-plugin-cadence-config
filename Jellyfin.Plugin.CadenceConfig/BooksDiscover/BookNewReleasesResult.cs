using System.Collections.Generic;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary><c>GET /Cadence/Books/Discover/NewReleases</c>: recent books from the authors already on Cadence.</summary>
    public sealed class BookNewReleasesResult
    {
        /// <summary>Gets or sets the books of this year and last, newest year first then by title.</summary>
        public IReadOnlyList<DiscoverBook> Books { get; set; } = new List<DiscoverBook>();

        /// <summary>Gets or sets how many library authors were scanned (0 = the Books library has no audiobooks yet).</summary>
        public int Authors { get; set; }

        /// <summary>Gets or sets a value indicating whether the last refresh covered every library author.</summary>
        public bool Complete { get; set; }

        /// <summary>Gets or sets a value indicating whether a refresh is running right now (the first one after startup takes a few minutes).</summary>
        public bool Scanning { get; set; }

        /// <summary>Gets or sets when the shelf was last refreshed, or null before the first refresh.</summary>
        public System.DateTimeOffset? RefreshedAt { get; set; }
    }
}
