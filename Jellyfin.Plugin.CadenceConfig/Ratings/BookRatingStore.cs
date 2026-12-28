using System;
using System.Collections.Generic;
using System.Linq;

namespace Jellyfin.Plugin.CadenceConfig.Ratings
{
    /// <summary>
    /// Pure operations over the persisted rating list: list a user's ratings, upsert, remove. Each
    /// mutation returns a NEW array (the caller persists it). One rating per (user, item).
    /// </summary>
    public static class BookRatingStore
    {
        /// <summary>The lowest star rating.</summary>
        public const int MinRating = 1;

        /// <summary>The highest star rating.</summary>
        public const int MaxRating = 5;

        /// <summary>Whether a value is a legal star rating (a whole number of stars, 1–5).</summary>
        /// <param name="rating">The candidate.</param>
        /// <returns>True when storable.</returns>
        public static bool IsValidRating(int rating) => rating >= MinRating && rating <= MaxRating;

        /// <summary>The ratings one user has made, most recent first.</summary>
        /// <param name="ratings">Every stored rating.</param>
        /// <param name="userId">The user.</param>
        /// <returns>That user's ratings only.</returns>
        public static BookRating[] ForUser(IEnumerable<BookRating>? ratings, Guid userId)
        {
            return (ratings ?? Array.Empty<BookRating>())
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.RatedAt)
                .ToArray();
        }

        /// <summary>One user's rating of one item, or null.</summary>
        /// <param name="ratings">Every stored rating.</param>
        /// <param name="userId">The user.</param>
        /// <param name="itemId">The item.</param>
        /// <returns>The rating, or null when unrated.</returns>
        public static BookRating? Find(IEnumerable<BookRating>? ratings, Guid userId, Guid itemId)
        {
            return (ratings ?? Array.Empty<BookRating>()).FirstOrDefault(r => r.UserId == userId && r.ItemId == itemId);
        }

        /// <summary>The list with this (user, item) rating added or replaced.</summary>
        /// <param name="ratings">Every stored rating.</param>
        /// <param name="rating">The rating to store.</param>
        /// <returns>A new array.</returns>
        public static BookRating[] Upsert(IEnumerable<BookRating>? ratings, BookRating rating)
        {
            return Remove(ratings, rating.UserId, rating.ItemId).Append(rating).ToArray();
        }

        /// <summary>The list without this (user, item) rating. A no-op when absent.</summary>
        /// <param name="ratings">Every stored rating.</param>
        /// <param name="userId">The user.</param>
        /// <param name="itemId">The item.</param>
        /// <returns>A new array.</returns>
        public static BookRating[] Remove(IEnumerable<BookRating>? ratings, Guid userId, Guid itemId)
        {
            return (ratings ?? Array.Empty<BookRating>())
                .Where(r => !(r.UserId == userId && r.ItemId == itemId))
                .ToArray();
        }
    }
}
