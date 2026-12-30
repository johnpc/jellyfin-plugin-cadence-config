using System;
using System.Collections.Generic;
using System.Linq;

namespace Jellyfin.Plugin.CadenceConfig.Community
{
    /// <summary>
    /// Where one reader stands on one book, derived from their per-part play state: finished when every
    /// part is played, otherwise reading once any part has a saved position or is played. Readers who never
    /// touched the book have no progress. Pure.
    /// </summary>
    /// <param name="UserId">The reader.</param>
    /// <param name="Book">The book.</param>
    /// <param name="Kind"><see cref="CommunityKind.Finished"/> or <see cref="CommunityKind.Reading"/>.</param>
    /// <param name="At">The latest time the reader played any part, or null when Jellyfin holds no date.</param>
    public sealed record ReaderProgress(Guid UserId, CommunityBook Book, CommunityKind Kind, DateTimeOffset? At)
    {
        /// <summary>Every reader's progress on every book they have started.</summary>
        /// <param name="rows">Reader-state rows (one per user per part).</param>
        /// <param name="byPart">Part id → book (<see cref="BookGrouping.ByPart"/>).</param>
        /// <returns>One entry per (reader, started book).</returns>
        public static IReadOnlyList<ReaderProgress> Of(IEnumerable<ReaderStateRow> rows, IReadOnlyDictionary<Guid, CommunityBook> byPart)
        {
            ArgumentNullException.ThrowIfNull(rows);
            ArgumentNullException.ThrowIfNull(byPart);
            return rows
                .Where(r => byPart.ContainsKey(r.ItemId))
                .GroupBy(r => (r.UserId, Book: byPart[r.ItemId]))
                .Select(g => Of(g.Key.UserId, g.Key.Book, g))
                .Where(p => p != null)
                .Select(p => p!)
                .ToList();
        }

        private static ReaderProgress? Of(Guid userId, CommunityBook book, IEnumerable<ReaderStateRow> rows)
        {
            var touched = rows.Where(r => r.Played || r.PositionTicks > 0).ToList();
            if (touched.Count == 0)
            {
                return null;
            }

            var played = touched.Where(r => r.Played).Select(r => r.ItemId).Distinct().Count();
            var kind = played >= book.PartIds.Count ? CommunityKind.Finished : CommunityKind.Reading;
            return new ReaderProgress(userId, book, kind, touched.Max(r => r.LastPlayedDate));
        }
    }
}
