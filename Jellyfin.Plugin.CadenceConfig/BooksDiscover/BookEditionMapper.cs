using System;
using System.Collections.Generic;
using System.Linq;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>
    /// Shapes BookGrab's listings into the editions sheet: m4b first (one file, chaptered — what the
    /// Books library wants), then the most seeded. Turns a BookGrab failure into the one-line
    /// <see cref="BookEditionsResult.Error"/> the client shows verbatim. Pure.
    /// </summary>
    public static class BookEditionMapper
    {
        /// <summary>The editions result for a BookGrab answer.</summary>
        /// <param name="search">What BookGrab returned.</param>
        /// <returns>Sorted editions, or an empty list with the error sentence.</returns>
        public static BookEditionsResult Map(BookGrabSearchResult search)
        {
            if (search.Status != BookGrabStatus.Ok)
            {
                return new BookEditionsResult { Error = BookGrabErrorText.Sentence(search.Error) };
            }

            return new BookEditionsResult { Editions = Sort(search.Books.Where(b => !string.IsNullOrWhiteSpace(b.Link)).Select(Edition)) };
        }

        /// <summary>m4b editions first, then by seeders descending.</summary>
        /// <param name="editions">The editions.</param>
        /// <returns>The sorted list.</returns>
        public static IReadOnlyList<BookEdition> Sort(IEnumerable<BookEdition> editions) =>
            editions
                .OrderByDescending(e => IsM4b(e.Format))
                .ThenByDescending(e => e.Seeders)
                .ToList();

        /// <summary>Whether a listed format is (or includes) m4b.</summary>
        /// <param name="format">The format as listed, e.g. <c>m4b</c> or <c>mp3 m4b</c>.</param>
        /// <returns>True for m4b.</returns>
        public static bool IsM4b(string? format) =>
            format != null && format.Contains("m4b", StringComparison.OrdinalIgnoreCase);

        private static BookEdition Edition(BookGrabBook book) => new()
        {
            Id = book.Id ?? string.Empty,
            Title = book.Title ?? string.Empty,
            Author = book.Author ?? string.Empty,
            Narrator = string.IsNullOrWhiteSpace(book.Narrator) ? null : book.Narrator,
            Format = book.Format ?? string.Empty,
            Length = string.IsNullOrWhiteSpace(book.Length) ? null : book.Length,
            Size = string.IsNullOrWhiteSpace(book.Size) ? null : book.Size,
            Seeders = book.Seeders,
            TorrentLink = book.Link ?? string.Empty,
            Source = GrabSource.Normalize(book.Source, book.Link),
            ReleaseTitle = string.IsNullOrWhiteSpace(book.ReleaseTitle) ? null : book.ReleaseTitle,
        };
    }
}
