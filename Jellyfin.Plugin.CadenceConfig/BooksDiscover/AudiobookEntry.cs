namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>One AudioBook item Cadence has: the fields the on-Cadence check and the author scan read.</summary>
    public sealed class AudiobookEntry
    {
        /// <summary>Initializes a new instance of the <see cref="AudiobookEntry"/> class.</summary>
        /// <param name="itemId">The Jellyfin item id (32 hex digits).</param>
        /// <param name="name">The item name (often the part or the book title).</param>
        /// <param name="album">The album tag (the book title when the book has parts), or null.</param>
        /// <param name="author">The author field (first album artist, else first artist), or null.</param>
        /// <param name="indexNumber">The part number, or null.</param>
        public AudiobookEntry(string itemId, string? name, string? album, string? author, int? indexNumber)
        {
            ItemId = itemId;
            Name = name ?? string.Empty;
            Album = album;
            Author = author;
            IndexNumber = indexNumber;
        }

        /// <summary>Gets the Jellyfin item id.</summary>
        public string ItemId { get; }

        /// <summary>Gets the item name.</summary>
        public string Name { get; }

        /// <summary>Gets the album tag, or null.</summary>
        public string? Album { get; }

        /// <summary>Gets the author field, or null.</summary>
        public string? Author { get; }

        /// <summary>Gets the part number, or null.</summary>
        public int? IndexNumber { get; }
    }
}
