using System;

namespace Jellyfin.Plugin.CadenceConfig.Api
{
    /// <summary>The caller's bookmarks in one book.</summary>
    public sealed class BookBookmarksResult
    {
        /// <summary>Gets or sets the bookmarks, earliest moment in the book first.</summary>
        public BookBookmarkResult[] Bookmarks { get; set; } = Array.Empty<BookBookmarkResult>();
    }
}
