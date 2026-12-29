using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>
    /// Hardcover first, Open Library as the fallback: a list is read from Hardcover when a token is set and
    /// Open Library answers only when Hardcover is unconfigured or that one call failed. A single book is read
    /// from whichever source its key names — a Hardcover id means nothing to Open Library and vice versa.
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
            FirstAsync(c => c.TrendingAsync(cancellationToken));

        /// <inheritdoc />
        public Task<IReadOnlyList<CatalogBook>?> PopularNewAsync(CancellationToken cancellationToken) =>
            FirstAsync(c => c.PopularNewAsync(cancellationToken));

        /// <inheritdoc />
        public Task<IReadOnlyList<CatalogBook>?> SearchAsync(string query, CancellationToken cancellationToken) =>
            FirstAsync(c => c.SearchAsync(query, cancellationToken));

        /// <inheritdoc />
        public Task<IReadOnlyList<CatalogBook>?> ByAuthorAsync(string author, CancellationToken cancellationToken) =>
            FirstAsync(c => c.ByAuthorAsync(author, cancellationToken));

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
