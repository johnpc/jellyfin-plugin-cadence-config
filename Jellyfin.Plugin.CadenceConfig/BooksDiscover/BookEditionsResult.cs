using System.Collections.Generic;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>
    /// <c>GET /Cadence/Books/Discover/Editions</c>: the editions BookGrab found, or why it could not look
    /// (<see cref="Error"/> is shown verbatim — a MyAnonamouse session problem is for the admin to fix).
    /// </summary>
    public sealed class BookEditionsResult
    {
        /// <summary>Gets or sets the editions, m4b first then most seeded (empty on an error).</summary>
        public IReadOnlyList<BookEdition> Editions { get; set; } = new List<BookEdition>();

        /// <summary>Gets or sets BookGrab's error as "<c>error — hint</c>", or null when the search worked.</summary>
        public string? Error { get; set; }
    }
}
