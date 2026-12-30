using System;
using System.Collections.Generic;
using System.Linq;
using Jellyfin.Plugin.CadenceConfig.Ratings;
using Jellyfin.Plugin.CadenceConfig.Shelf;

namespace Jellyfin.Plugin.CadenceConfig.Community
{
    /// <summary>
    /// The "From the community" feed, pure: what this server's readers finished, are reading, rated and
    /// shelved — one Finished and one Reading item per book (readers counted), one Rated item per (reader,
    /// book), one Shelved item per (reader, book) unless that reader has started the book (reading beats
    /// shelving). Newest event first, at most <see cref="MaxItems"/>. Ratings and shelf entries of users
    /// Jellyfin no longer lists (disabled, deleted) and of books no longer in the library are left out; an
    /// item needs a date, so a finished book Jellyfin holds no last-played date for is not shown.
    /// </summary>
    public static class CommunityFeed
    {
        /// <summary>The most items the feed carries.</summary>
        public const int MaxItems = 20;

        /// <summary>Builds the feed.</summary>
        /// <param name="rows">Every enabled user's play state on every AudioBook part.</param>
        /// <param name="ratings">Every stored rating.</param>
        /// <param name="shelf">Every stored shelf entry.</param>
        /// <param name="userNames">Enabled users by id.</param>
        /// <returns>The items, newest first.</returns>
        public static IReadOnlyList<CommunityItem> Build(
            IReadOnlyList<ReaderStateRow> rows,
            IEnumerable<BookRating> ratings,
            IEnumerable<ShelfEntry> shelf,
            IReadOnlyDictionary<Guid, string> userNames)
        {
            ArgumentNullException.ThrowIfNull(rows);
            ArgumentNullException.ThrowIfNull(ratings);
            ArgumentNullException.ThrowIfNull(shelf);
            ArgumentNullException.ThrowIfNull(userNames);

            var byPart = BookGrouping.ByPart(BookGrouping.Books(rows));
            var progress = ReaderProgress.Of(rows, byPart);
            var items = new List<CommunityItem>();
            items.AddRange(Counted(progress, CommunityKind.Finished));
            items.AddRange(Counted(progress, CommunityKind.Reading));
            items.AddRange(Rated(ratings, byPart, userNames));
            items.AddRange(Shelved(shelf, byPart, userNames, progress));
            return items
                .OrderByDescending(i => i.At)
                .ThenBy(i => i.Book.Title, StringComparer.Ordinal)
                .ThenBy(i => i.Kind)
                .Take(MaxItems)
                .ToList();
        }

        private static IEnumerable<CommunityItem> Counted(IEnumerable<ReaderProgress> progress, CommunityKind kind)
        {
            return progress
                .Where(p => p.Kind == kind)
                .GroupBy(p => p.Book.ItemId)
                .Select(g => (Book: g.First().Book, Users: g.Select(p => p.UserId).Distinct().ToList(), At: g.Max(p => p.At)))
                .Where(x => x.At != null)
                .Select(x => new CommunityItem(kind, x.Book, x.Users, null, null, x.At!.Value));
        }

        private static IEnumerable<CommunityItem> Rated(IEnumerable<BookRating> ratings, IReadOnlyDictionary<Guid, CommunityBook> byPart, IReadOnlyDictionary<Guid, string> userNames)
        {
            return ratings
                .Where(r => byPart.ContainsKey(r.ItemId) && userNames.ContainsKey(r.UserId))
                .GroupBy(r => (r.UserId, byPart[r.ItemId].ItemId))
                .Select(g => g.OrderByDescending(r => r.RatedAt).First())
                .Select(r => new CommunityItem(CommunityKind.Rated, byPart[r.ItemId], new[] { r.UserId }, userNames[r.UserId], r.Rating, r.RatedAt));
        }

        private static IEnumerable<CommunityItem> Shelved(IEnumerable<ShelfEntry> shelf, IReadOnlyDictionary<Guid, CommunityBook> byPart, IReadOnlyDictionary<Guid, string> userNames, IEnumerable<ReaderProgress> progress)
        {
            var started = progress.Select(p => (p.UserId, p.Book.ItemId)).ToHashSet();
            return shelf
                .Where(e => byPart.ContainsKey(e.ItemId) && userNames.ContainsKey(e.UserId))
                .Where(e => !started.Contains((e.UserId, byPart[e.ItemId].ItemId)))
                .GroupBy(e => (e.UserId, byPart[e.ItemId].ItemId))
                .Select(g => g.OrderBy(e => e.AddedAt).First())
                .Select(e => new CommunityItem(CommunityKind.Shelved, byPart[e.ItemId], new[] { e.UserId }, userNames[e.UserId], null, e.AddedAt));
        }
    }
}
