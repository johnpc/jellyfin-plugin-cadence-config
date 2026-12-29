using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>BookGrab's <c>GET /api/search</c> page: <c>{ books, hasMore, totalResults }</c>.</summary>
    public sealed class BookGrabSearchResponse
    {
        /// <summary>Gets or sets the listings.</summary>
        [JsonPropertyName("books")]
        public IReadOnlyList<BookGrabBook>? Books { get; set; }

        /// <summary>Gets or sets the total hit count.</summary>
        [JsonPropertyName("totalResults")]
        public int TotalResults { get; set; }
    }
}
