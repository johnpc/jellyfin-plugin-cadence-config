using System.Collections.Generic;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary><c>GET /Cadence/Books/Discover/Trending</c> and <c>…/Search</c>: decorated books (empty when Open Library failed).</summary>
    public sealed class DiscoverBooksResult
    {
        /// <summary>Gets or sets the books.</summary>
        public IReadOnlyList<DiscoverBook> Books { get; set; } = new List<DiscoverBook>();
    }
}
