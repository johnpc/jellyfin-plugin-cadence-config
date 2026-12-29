using System;
using System.Collections.Generic;
using System.Linq;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>
    /// Which of an author's books count as new: published this year or last. Catalogs list placeholder
    /// future books ("Ghostbloods 3", 2030) and undated ones, so anything after this year or without a
    /// year is dropped. Also owns the author cap and the new-releases order. Pure.
    /// </summary>
    public static class BookReleaseWindow
    {
        /// <summary>How many library authors are scanned at most.</summary>
        public const int AuthorCap = 40;

        /// <summary>Whether a publication year is new as of <paramref name="thisYear"/>: in [thisYear-1, thisYear].</summary>
        /// <param name="year">The book's publication year, or null.</param>
        /// <param name="thisYear">The current year.</param>
        /// <returns>True when new.</returns>
        public static bool IsRecent(int? year, int thisYear) =>
            year is { } y && y >= thisYear - 1 && y <= thisYear;

        /// <summary>The recent books among an author's, distinct by key, as of <paramref name="thisYear"/>.</summary>
        /// <param name="books">The books.</param>
        /// <param name="thisYear">The current year.</param>
        /// <returns>The recent books.</returns>
        public static IReadOnlyList<CatalogBook> Recent(IEnumerable<CatalogBook> books, int thisYear) =>
            books.Where(b => IsRecent(b.Year, thisYear)).DistinctBy(b => b.Key, StringComparer.Ordinal).ToList();

        /// <summary>Which library authors are scanned: distinct names, alphabetical, the first <see cref="AuthorCap"/> — the same every time for the same library, so the cached answer is stable.</summary>
        /// <param name="names">The library's author names, duplicates tolerated.</param>
        /// <returns>At most <see cref="AuthorCap"/> names, alphabetical.</returns>
        public static IReadOnlyList<string> Authors(IEnumerable<string?> names) =>
            names
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Select(n => n!.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                .Take(AuthorCap)
                .ToList();

        /// <summary>Newest year first, then by title.</summary>
        /// <param name="books">The decorated books.</param>
        /// <returns>The sorted list.</returns>
        public static IReadOnlyList<DiscoverBook> NewestFirst(IEnumerable<DiscoverBook> books) =>
            books.OrderByDescending(b => b.Year ?? int.MinValue).ThenBy(b => b.Title, StringComparer.OrdinalIgnoreCase).ToList();
    }
}
