using System;

namespace Jellyfin.Plugin.CadenceConfig.Ratings
{
    /// <summary>
    /// One user's star rating of one audiobook. The item is the book's representative Jellyfin item
    /// (its first part — the id the Cadence client uses for the whole book).
    /// </summary>
    public sealed class BookRating
    {
        /// <summary>Gets or sets the Jellyfin user who rated.</summary>
        public Guid UserId { get; set; }

        /// <summary>Gets or sets the rated item.</summary>
        public Guid ItemId { get; set; }

        /// <summary>Gets or sets the rating, 1–5 stars (see <see cref="BookRatingStore.IsValidRating"/>).</summary>
        public int Rating { get; set; }

        /// <summary>Gets or sets when the rating was last set (server UTC).</summary>
        public DateTimeOffset RatedAt { get; set; }
    }
}
