using System;
using System.Collections.Generic;
using System.Linq;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>
    /// Keeps a discovery shelf useful for an audiobook listener: Hardcover lists an author's
    /// translations as separate books ("Den lille prins", "Kocamın Karısı"), and many entries have no
    /// audiobook at all, which drowned "New from authors" on the live server. A book stays when it has an
    /// audiobook edition AND is English — any listed edition <c>en</c>, or no language named at all
    /// (unknown is not foreign). Search results are never filtered — the reader typed what they wanted. Pure.
    /// </summary>
    public static class EnglishShelf
    {
        /// <summary>Whether the book belongs on the shelf.</summary>
        /// <param name="book">The catalog book.</param>
        /// <returns>True for an English (or language-unknown) book that has an audiobook edition.</returns>
        public static bool Keeps(CatalogBook book) =>
            book.HasAudiobook == true
            && (book.Languages.Count == 0 || book.Languages.Any(l => string.Equals(l, "en", StringComparison.OrdinalIgnoreCase)));

        /// <summary>The shelf without foreign-language-only books, in the same order.</summary>
        /// <param name="books">The shelf, or null when the catalog failed.</param>
        /// <returns>The filtered shelf, or null.</returns>
        public static IReadOnlyList<CatalogBook>? Filter(IReadOnlyList<CatalogBook>? books) =>
            books?.Where(Keeps).ToList();
    }
}
