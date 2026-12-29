using System;
using System.Collections.Generic;
using System.Linq;
using Jellyfin.Plugin.CadenceConfig.BooksDiscover;

namespace Jellyfin.Plugin.CadenceConfig.Shelf
{
    /// <summary>
    /// Pure operations over the persisted request list: a user's pending requests, upsert, remove, prune.
    /// Each mutation returns a NEW array (the caller persists it). One record per (user, book key —
    /// <see cref="RecentGrabs.KeyOf"/>); asking again for the same book refreshes <c>RequestedAt</c>.
    /// A request with a blank title has no key and is never stored. Requests older than <see cref="Ttl"/>
    /// are dropped by <see cref="Prune"/>, which every read-modify-write runs first.
    /// </summary>
    public static class ShelfRequestStore
    {
        /// <summary>How long a request is kept before it is given up on.</summary>
        public static readonly TimeSpan Ttl = TimeSpan.FromDays(30);

        /// <summary>One user's pending requests, most recently requested first.</summary>
        /// <param name="requests">Every stored request.</param>
        /// <param name="userId">The user.</param>
        /// <returns>That user's requests only.</returns>
        public static ShelfRequest[] ForUser(IEnumerable<ShelfRequest>? requests, Guid userId)
        {
            return (requests ?? Array.Empty<ShelfRequest>())
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.RequestedAt)
                .ToArray();
        }

        /// <summary>
        /// The list with this request stored: appended when the (user, book) is new, replaced when it was
        /// already pending (so <c>RequestedAt</c> moves to the new one). Unchanged for a blank title.
        /// </summary>
        /// <param name="requests">Every stored request.</param>
        /// <param name="request">The request to store.</param>
        /// <returns>A new array (the input array when nothing was stored).</returns>
        public static ShelfRequest[] Upsert(IEnumerable<ShelfRequest>? requests, ShelfRequest request)
        {
            var list = (requests ?? Array.Empty<ShelfRequest>()).ToArray();
            var key = RecentGrabs.KeyOf(request.Title, request.Author);
            if (key.Length == 0)
            {
                return list;
            }

            return list
                .Where(r => !Matches(r, request.UserId, key))
                .Append(request)
                .ToArray();
        }

        /// <summary>The list without this user's request for that book. A no-op when absent or for a blank title.</summary>
        /// <param name="requests">Every stored request.</param>
        /// <param name="userId">The user.</param>
        /// <param name="title">The book title.</param>
        /// <param name="author">The author, or null.</param>
        /// <returns>A new array.</returns>
        public static ShelfRequest[] Remove(IEnumerable<ShelfRequest>? requests, Guid userId, string? title, string? author)
        {
            var key = RecentGrabs.KeyOf(title, author);
            return (requests ?? Array.Empty<ShelfRequest>())
                .Where(r => key.Length == 0 || !Matches(r, userId, key))
                .ToArray();
        }

        /// <summary>The list without every request older than <see cref="Ttl"/> at <paramref name="now"/>.</summary>
        /// <param name="requests">Every stored request.</param>
        /// <param name="now">The current time.</param>
        /// <returns>A new array.</returns>
        public static ShelfRequest[] Prune(IEnumerable<ShelfRequest>? requests, DateTimeOffset now)
        {
            return (requests ?? Array.Empty<ShelfRequest>())
                .Where(r => now - r.RequestedAt < Ttl)
                .ToArray();
        }

        private static bool Matches(ShelfRequest stored, Guid userId, string key) =>
            stored.UserId == userId && string.Equals(RecentGrabs.KeyOf(stored.Title, stored.Author), key, StringComparison.Ordinal);
    }
}
