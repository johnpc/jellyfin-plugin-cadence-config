using Jellyfin.Plugin.CadenceConfig.Bookmarks;

namespace Jellyfin.Plugin.CadenceConfig.Api
{
    /// <summary>One of the caller's bookmarks, as the client sees it.</summary>
    public sealed class BookBookmarkResult
    {
        /// <summary>Gets or sets the bookmark id, in 32-hex form.</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the book's item id, in Jellyfin's 32-hex form (as /Items returns it).</summary>
        public string ItemId { get; set; } = string.Empty;

        /// <summary>Gets or sets the part's item id, 32-hex.</summary>
        public string PartId { get; set; } = string.Empty;

        /// <summary>Gets or sets the position inside the part, in seconds.</summary>
        public double PositionSeconds { get; set; }

        /// <summary>Gets or sets the position inside the whole book, in seconds.</summary>
        public double GlobalSeconds { get; set; }

        /// <summary>Gets or sets the chapter label, or null.</summary>
        public string? Chapter { get; set; }

        /// <summary>Gets or sets the note, or null.</summary>
        public string? Note { get; set; }

        /// <summary>Gets or sets when it was made, ISO-8601 UTC.</summary>
        public string CreatedAt { get; set; } = string.Empty;

        /// <summary>Maps a stored bookmark to the wire shape.</summary>
        /// <param name="b">The stored bookmark.</param>
        /// <returns>The DTO.</returns>
        public static BookBookmarkResult From(BookBookmark b)
        {
            return new BookBookmarkResult
            {
                Id = b.Id.ToString("N"),
                ItemId = b.ItemId.ToString("N"),
                PartId = b.PartId.ToString("N"),
                PositionSeconds = b.PositionSeconds,
                GlobalSeconds = b.GlobalSeconds,
                Chapter = b.Chapter,
                Note = b.Note,
                CreatedAt = b.CreatedAt.ToUniversalTime().ToString("o"),
            };
        }
    }
}
