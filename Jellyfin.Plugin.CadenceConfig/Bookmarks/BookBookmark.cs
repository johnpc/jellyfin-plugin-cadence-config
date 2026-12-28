using System;

namespace Jellyfin.Plugin.CadenceConfig.Bookmarks
{
    /// <summary>
    /// One moment a user marked inside an audiobook, with an optional note. The item is the book's
    /// representative Jellyfin item (its first part — the id the Cadence client uses for the whole
    /// book); the part is the file that was playing, and the position is inside that file.
    /// </summary>
    public sealed class BookBookmark
    {
        /// <summary>Gets or sets the bookmark's own id.</summary>
        public Guid Id { get; set; }

        /// <summary>Gets or sets the Jellyfin user who made it.</summary>
        public Guid UserId { get; set; }

        /// <summary>Gets or sets the book (its representative item).</summary>
        public Guid ItemId { get; set; }

        /// <summary>Gets or sets the part that was playing.</summary>
        public Guid PartId { get; set; }

        /// <summary>Gets or sets the position inside the part, in seconds.</summary>
        public double PositionSeconds { get; set; }

        /// <summary>Gets or sets the position inside the whole book, in seconds (what the list is ordered by).</summary>
        public double GlobalSeconds { get; set; }

        /// <summary>Gets or sets the chapter (or part) name at that moment, when the client knew it.</summary>
        public string? Chapter { get; set; }

        /// <summary>Gets or sets the user's note, or null when they left none.</summary>
        public string? Note { get; set; }

        /// <summary>Gets or sets when it was made (server UTC).</summary>
        public DateTimeOffset CreatedAt { get; set; }
    }
}
