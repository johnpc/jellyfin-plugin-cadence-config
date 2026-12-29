using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>
    /// Hardcover first, Open Library as the fallback. SEARCH falls back to Open Library when Hardcover is
    /// unconfigured or that one call failed — the reader typed a title and any answer beats none. The SHELVES
    /// (trending, popular, by author) fall back only when Hardcover is unconfigured: an Open Library shelf
    /// carries no audiobook or language facts, so after a Hardcover failure (a 429, say) it filled the live
    /// "New from authors" shelf with translations and emptied "Popular". A failed shelf read stays a failure
    /// and the service shows an empty shelf. A single book is read from whichever source its key names.
    /// </summary>
    public sealed class BookCatalogChain : IBookCatalog
    {
        private readonly IBookCatalog _hardcover;
        private readonly Func<bool> _hardcoverConfigured;
        private readonly IBookCatalog _openLibrary;

        /// <summary>Initializes a new instance of the <see cref="BookCatalogChain"/> class.</summary>
        /// <param name="hardcover">Hardcover.</param>
        /// <param name="hardcoverConfigured">Whether a Hardcover token is set right now.</param>
        /// <param name="openLibrary">Open Library.</param>
        public BookCatalogChain(IBookCatalog hardcover, Func<bool> hardcoverConfigured, IBookCatalog openLibrary)
        {
            _hardcover = hardcover;
            _hardcoverConfigured = hardcoverConfigured;
            _openLibrary = openLibrary;
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<CatalogBook>?> TrendingAsync(CancellationToken cancellationToken) =>
            ShelfAsync(c => c.TrendingAsync(cancellationToken));

        /// <inheritdoc />
        public Task<IReadOnlyList<CatalogBook>?> PopularNewAsync(CancellationToken cancellationToken) =>
            ShelfAsync(c => c.PopularNewAsync(cancellationToken));

        /// <inheritdoc />
        public Task<IReadOnlyList<CatalogBook>?> SearchAsync(string query, CancellationToken cancellationToken) =>
            FirstAsync(c => c.SearchAsync(query, cancellationToken));

        /// <inheritdoc />
        public Task<IReadOnlyList<CatalogBook>?> ByAuthorAsync(string author, CancellationToken cancellationToken) =>
            ShelfAsync(c => c.ByAuthorAsync(author, cancellationToken));

        /// <summary>The book a prefixed key names, from its own source.</summary>
        /// <param name="id">The full key (<c>hc:…</c> or <c>ol:…</c>).</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The book, or null for an unknown key or source failure.</returns>
        public Task<CatalogBook?> GetAsync(string id, CancellationToken cancellationToken)
        {
            return CatalogKey.Split(id) switch
            {
                (BookSource.Hardcover, var hcId) => _hardcover.GetAsync(hcId, cancellationToken),
                (BookSource.OpenLibrary, var olId) => _openLibrary.GetAsync(olId, cancellationToken),
                _ => Task.FromResult<CatalogBook?>(null),
            };
        }

        /// <summary>A shelf: Hardcover when configured (its failure is the answer), else Open Library.</summary>
        private Task<IReadOnlyList<CatalogBook>?> ShelfAsync(Func<IBookCatalog, Task<IReadOnlyList<CatalogBook>?>> read) =>
            _hardcoverConfigured() ? read(_hardcover) : read(_openLibrary);

        private async Task<IReadOnlyList<CatalogBook>?> FirstAsync(Func<IBookCatalog, Task<IReadOnlyList<CatalogBook>?>> read)
        {
            if (_hardcoverConfigured())
            {
                var fromHardcover = await read(_hardcover).ConfigureAwait(false);
                if (fromHardcover != null)
                {
                    return fromHardcover;
                }
            }

            return await read(_openLibrary).ConfigureAwait(false);
        }
    }
}
