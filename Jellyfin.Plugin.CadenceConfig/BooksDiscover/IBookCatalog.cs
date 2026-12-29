using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>
    /// What Discover books reads from a book catalog. A list answers <c>null</c> when the source is not
    /// configured or failed (so the next source can be asked) and empty when it answered with nothing; the
    /// single lookup answers null for both.
    /// </summary>
    public interface IBookCatalog
    {
        /// <summary>The books trending now (Hardcover's last 30 days, Open Library's week).</summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The books, or null when the source could not answer.</returns>
        Task<IReadOnlyList<CatalogBook>?> TrendingAsync(CancellationToken cancellationToken);

        /// <summary>The most-read books released in the last 60 days (Hardcover only; others answer null).</summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The books, or null when the source cannot answer.</returns>
        Task<IReadOnlyList<CatalogBook>?> PopularNewAsync(CancellationToken cancellationToken);

        /// <summary>Books matching a free-text search (20 at most).</summary>
        /// <param name="query">The search text.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The books, or null when the source could not answer.</returns>
        Task<IReadOnlyList<CatalogBook>?> SearchAsync(string query, CancellationToken cancellationToken);

        /// <summary>An author's newest books (6 at most, newest first).</summary>
        /// <param name="author">The author's name.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The books, or null when the source could not answer.</returns>
        Task<IReadOnlyList<CatalogBook>?> ByAuthorAsync(string author, CancellationToken cancellationToken);

        /// <summary>One book by its source id (the part of the key after the prefix), description included.</summary>
        /// <param name="id">The source id.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The book, or null when unknown or the source failed.</returns>
        Task<CatalogBook?> GetAsync(string id, CancellationToken cancellationToken);
    }
}
