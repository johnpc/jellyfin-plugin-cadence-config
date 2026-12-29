using System.Threading;
using System.Threading.Tasks;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>
    /// BookGrab (MyAnonamouse search + Transmission download) as Discover uses it. BookGrab has no auth
    /// of its own — it is LAN-only — so the plugin is the only thing standing between a signed-in user
    /// and a download; every call is proxied, never the URL handed out.
    /// </summary>
    public interface IBookGrabClient
    {
        /// <summary>Gets a value indicating whether a BookGrab URL is configured.</summary>
        bool IsConfigured { get; }

        /// <summary>BookGrab's readiness (<c>GET /api/status</c>, 5 s timeout).</summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The status, or null when BookGrab did not answer usably (or is not configured).</returns>
        Task<BookGrabStatusResponse?> StatusAsync(CancellationToken cancellationToken);

        /// <summary>Audiobook listings for a query (<c>GET /api/search?category=audiobook&amp;lang=en&amp;sort=seeds</c>).</summary>
        /// <param name="query">The search text (title and author).</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The listings, or the error.</returns>
        Task<BookGrabSearchResult> SearchAsync(string query, CancellationToken cancellationToken);

        /// <summary>Queues a download (<c>POST /api/grab</c>, category audiobook) — a torrent to Transmission or an NZB to SABnzbd.</summary>
        /// <param name="order">The edition's link, source and the book it is for.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The acknowledgement, or the error.</returns>
        Task<BookGrabGrabResult> GrabAsync(GrabOrder order, CancellationToken cancellationToken);
    }
}
