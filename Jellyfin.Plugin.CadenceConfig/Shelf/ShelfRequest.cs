using System;

namespace Jellyfin.Plugin.CadenceConfig.Shelf
{
    /// <summary>
    /// One book a user asked Cadence to fetch (a queued BookGrab) that is not on their shelf yet. The
    /// moment the audiobook library has it, the request turns into a <see cref="ShelfEntry"/> and is dropped.
    /// Identified by (user, <see cref="BooksDiscover.RecentGrabs.KeyOf"/> of title and author).
    /// </summary>
    public sealed class ShelfRequest
    {
        /// <summary>Gets or sets the Jellyfin user who asked for the book.</summary>
        public Guid UserId { get; set; }

        /// <summary>Gets or sets the book title as the grab carried it.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the author as the grab carried it, or null.</summary>
        public string? Author { get; set; }

        /// <summary>Gets or sets when the book was (last) requested (server UTC). A repeat request moves it.</summary>
        public DateTimeOffset RequestedAt { get; set; }
    }
}
