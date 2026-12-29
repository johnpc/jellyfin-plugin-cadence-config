using System;

namespace Jellyfin.Plugin.CadenceConfig.Shelf
{
    /// <summary>
    /// One book on one user's bookshelf. The item is the book's representative Jellyfin item (its
    /// first part — the id the Cadence client uses for the whole book).
    /// </summary>
    public sealed class ShelfEntry
    {
        /// <summary>Gets or sets the Jellyfin user whose shelf this is.</summary>
        public Guid UserId { get; set; }

        /// <summary>Gets or sets the shelved item.</summary>
        public Guid ItemId { get; set; }

        /// <summary>Gets or sets when the book was added (server UTC). Never changes once stored.</summary>
        public DateTimeOffset AddedAt { get; set; }
    }
}
