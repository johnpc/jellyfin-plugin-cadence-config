using System;

namespace Jellyfin.Plugin.CadenceConfig.Ratings
{
    /// <summary>
    /// Per-user book ratings: list, rate, clear. Validates input, stamps the time, and serialises every
    /// read-modify-write on one lock so concurrent writes from two devices can't drop each other.
    /// </summary>
    public sealed class BookRatingsService
    {
        private readonly IBookRatingRepository _repository;
        private readonly Func<DateTimeOffset> _now;
        private readonly object _gate = new();

        /// <summary>Initializes a new instance of the <see cref="BookRatingsService"/> class.</summary>
        /// <param name="repository">The persisted list.</param>
        /// <param name="now">The clock (UTC).</param>
        public BookRatingsService(IBookRatingRepository repository, Func<DateTimeOffset> now)
        {
            _repository = repository;
            _now = now;
        }

        /// <summary>Everything this user has rated, most recent first.</summary>
        /// <param name="userId">The caller.</param>
        /// <returns>The caller's ratings only.</returns>
        public BookRating[] ListFor(Guid userId)
        {
            lock (_gate)
            {
                return BookRatingStore.ForUser(_repository.Load(), userId);
            }
        }

        /// <summary>Sets (or replaces) the caller's rating of an item.</summary>
        /// <param name="userId">The caller.</param>
        /// <param name="itemId">The item id as sent on the wire.</param>
        /// <param name="rating">The stars.</param>
        /// <returns>The outcome, with the stored rating when saved.</returns>
        public RateResult Rate(Guid userId, string? itemId, int rating)
        {
            if (!TryParseItem(itemId, out var item))
            {
                return new RateResult(RateOutcome.InvalidItem, null);
            }

            if (!BookRatingStore.IsValidRating(rating))
            {
                return new RateResult(RateOutcome.InvalidRating, null);
            }

            var stored = new BookRating { UserId = userId, ItemId = item, Rating = rating, RatedAt = _now() };
            lock (_gate)
            {
                _repository.Save(BookRatingStore.Upsert(_repository.Load(), stored));
            }

            return new RateResult(RateOutcome.Saved, stored);
        }

        /// <summary>Removes the caller's rating of an item. Idempotent.</summary>
        /// <param name="userId">The caller.</param>
        /// <param name="itemId">The item id as sent on the wire.</param>
        /// <returns>False when the item id is not a GUID; true otherwise (rated or not).</returns>
        public bool Clear(Guid userId, string? itemId)
        {
            if (!TryParseItem(itemId, out var item))
            {
                return false;
            }

            lock (_gate)
            {
                var before = _repository.Load();
                var after = BookRatingStore.Remove(before, userId, item);
                if (after.Length != before.Length)
                {
                    _repository.Save(after);
                }
            }

            return true;
        }

        /// <summary>A Jellyfin item id as sent on the wire (32-hex or dashed), never the empty GUID.</summary>
        /// <param name="itemId">The raw value.</param>
        /// <param name="item">The parsed id.</param>
        /// <returns>True when usable.</returns>
        private static bool TryParseItem(string? itemId, out Guid item)
        {
            return Guid.TryParse(itemId, out item) && item != Guid.Empty;
        }
    }
}
