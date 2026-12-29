using System;
using System.Collections.Generic;
using System.Linq;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>
    /// Keeps a discovery shelf in the reader's language: Hardcover lists an author's translations as
    /// separate books ("Den lille prins", "Ele e ela"), which drown the shelf. A book stays when any
    /// listed edition is English, or when Hardcover names no language at all (unknown is not foreign).
    /// Search results are never filtered — the reader typed what they wanted. Pure.
    /// </summary>
    public static class EnglishShelf
    {
        /// <summary>Whether the book belongs on an English shelf.</summary>
        /// <param name="book">The catalog book.</param>
        /// <returns>True for English or language-unknown books.</returns>
        public static bool Keeps(CatalogBook book) =>
            book.Languages.Count == 0 || book.Languages.Any(l => string.Equals(l, "en", StringComparison.OrdinalIgnoreCase));

        /// <summary>The shelf without foreign-language-only books, in the same order.</summary>
        /// <param name="books">The shelf, or null when the catalog failed.</param>
        /// <returns>The filtered shelf, or null.</returns>
        public static IReadOnlyList<CatalogBook>? Filter(IReadOnlyList<CatalogBook>? books) =>
            books?.Where(Keeps).ToList();
    }
}
