using Jellyfin.Plugin.CadenceConfig.Ratings;

namespace Jellyfin.Plugin.CadenceConfig.Api
{
    /// <summary>One of the caller's ratings, as the client sees it.</summary>
    public sealed class BookRatingResult
    {
        /// <summary>Gets or sets the item id, in Jellyfin's 32-hex form (as /Items returns it).</summary>
        public string ItemId { get; set; } = string.Empty;

        /// <summary>Gets or sets the stars, 1–5.</summary>
        public int Rating { get; set; }

        /// <summary>Gets or sets when it was last set, ISO-8601 UTC.</summary>
        public string RatedAt { get; set; } = string.Empty;

        /// <summary>Maps a stored rating to the wire shape.</summary>
        /// <param name="rating">The stored rating.</param>
        /// <returns>The DTO.</returns>
        public static BookRatingResult From(BookRating rating)
        {
            return new BookRatingResult
            {
                ItemId = rating.ItemId.ToString("N"),
                Rating = rating.Rating,
                RatedAt = rating.RatedAt.ToUniversalTime().ToString("o"),
            };
        }
    }
}
