using System;
using System.Collections.Generic;
using System.Linq;
using Jellyfin.Plugin.CadenceConfig.Storyteller;

namespace Jellyfin.Plugin.CadenceConfig.Community
{
    /// <summary>
    /// Pure grouping of reader-state rows into books, the way the Cadence client groups the library: parts
    /// whose album tags normalize alike (<see cref="BookMatcher.Normalize"/>) are one book, a file without an
    /// album is a book on its own, and a book's id is its first part by IndexNumber then Name.
    /// </summary>
    public static class BookGrouping
    {
        /// <summary>The books behind a set of rows (the rows repeat per user; each part counts once).</summary>
        /// <param name="rows">Reader-state rows, any order.</param>
        /// <returns>The books, in first-part order.</returns>
        public static IReadOnlyList<CommunityBook> Books(IEnumerable<ReaderStateRow> rows)
        {
            ArgumentNullException.ThrowIfNull(rows);
            var parts = rows
                .GroupBy(r => r.ItemId)
                .Select(g => g.First())
                .OrderBy(r => r.IndexNumber ?? 0)
                .ThenBy(r => r.Name, StringComparer.Ordinal)
                .ToList();

            return parts
                .GroupBy(KeyOf, StringComparer.Ordinal)
                .Select(g => new CommunityBook(
                    g.First().ItemId,
                    TitleOf(g.First()),
                    g.First().Author,
                    g.Select(p => p.ItemId).ToList()))
                .ToList();
        }

        /// <summary>Every part id → its book, so a shelf entry or rating keyed by any part finds the book.</summary>
        /// <param name="books">The books.</param>
        /// <returns>The lookup.</returns>
        public static IReadOnlyDictionary<Guid, CommunityBook> ByPart(IEnumerable<CommunityBook> books)
        {
            ArgumentNullException.ThrowIfNull(books);
            var lookup = new Dictionary<Guid, CommunityBook>();
            foreach (var book in books)
            {
                foreach (var part in book.PartIds)
                {
                    lookup[part] = book;
                }
            }

            return lookup;
        }

        private static string KeyOf(ReaderStateRow row)
        {
            var album = BookMatcher.Normalize(row.Album);
            return album.Length > 0 ? "album:" + album : "item:" + row.ItemId.ToString("N");
        }

        private static string TitleOf(ReaderStateRow first) =>
            BookMatcher.Normalize(first.Album).Length > 0 ? first.Album!.Trim() : first.Name;
    }
}
