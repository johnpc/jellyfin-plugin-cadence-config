using System;

namespace Jellyfin.Plugin.CadenceConfig.Community
{
    /// <summary>One "From the community" item as the client sees it.</summary>
    public sealed class CommunityItemResult
    {
        /// <summary>Gets or sets the kind: <c>Finished</c>, <c>Reading</c>, <c>Rated</c> or <c>Shelved</c>.</summary>
        public string Kind { get; set; } = string.Empty;

        /// <summary>Gets or sets the book's item id (its first part), in Jellyfin's 32-hex form.</summary>
        public string ItemId { get; set; } = string.Empty;

        /// <summary>Gets or sets the book title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the author, or null.</summary>
        public string? Author { get; set; }

        /// <summary>Gets or sets how many distinct readers are behind the item (1 for Rated/Shelved).</summary>
        public int Readers { get; set; }

        /// <summary>Gets or sets the reader's name for Rated/Shelved; null otherwise.</summary>
        public string? UserName { get; set; }

        /// <summary>Gets or sets the stars (1–5) for Rated; null otherwise.</summary>
        public int? Rating { get; set; }

        /// <summary>Gets or sets when the latest event behind the item happened, ISO-8601 UTC.</summary>
        public string At { get; set; } = string.Empty;

        /// <summary>Gets or sets a value indicating whether the caller is the reader, or among the readers, behind the item.</summary>
        public bool Mine { get; set; }

        /// <summary>Maps a feed item to the wire shape for one caller.</summary>
        /// <param name="item">The feed item.</param>
        /// <param name="caller">The signed-in user reading the feed.</param>
        /// <returns>The DTO.</returns>
        public static CommunityItemResult From(CommunityItem item, Guid caller)
        {
            ArgumentNullException.ThrowIfNull(item);
            return new CommunityItemResult
            {
                Kind = item.Kind.ToString(),
                ItemId = item.Book.ItemId.ToString("N"),
                Title = item.Book.Title,
                Author = item.Book.Author,
                Readers = item.Readers,
                UserName = item.UserName,
                Rating = item.Rating,
                At = item.At.ToUniversalTime().ToString("o"),
                Mine = item.IsMine(caller),
            };
        }
    }
}
