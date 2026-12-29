using Jellyfin.Plugin.CadenceConfig.Shelf;

namespace Jellyfin.Plugin.CadenceConfig.Api
{
    /// <summary>One book on the caller's shelf, as the client sees it.</summary>
    public sealed class ShelfEntryResult
    {
        /// <summary>Gets or sets the item id, in Jellyfin's 32-hex form (as /Items returns it).</summary>
        public string ItemId { get; set; } = string.Empty;

        /// <summary>Gets or sets when the book was added, ISO-8601 UTC.</summary>
        public string AddedAt { get; set; } = string.Empty;

        /// <summary>Maps a stored shelf entry to the wire shape.</summary>
        /// <param name="entry">The stored entry.</param>
        /// <returns>The DTO.</returns>
        public static ShelfEntryResult From(ShelfEntry entry)
        {
            return new ShelfEntryResult
            {
                ItemId = entry.ItemId.ToString("N"),
                AddedAt = entry.AddedAt.ToUniversalTime().ToString("o"),
            };
        }
    }
}
