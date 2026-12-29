using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.CadenceConfig.Metrics;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>
    /// Assembles the Discover books answers: the catalog's trending, popular-new, search and author lists
    /// (Hardcover first, Open Library behind it — <see cref="IBookCatalog"/>), decorated with what Cadence has
    /// (<see cref="IAudiobookLibrary"/>) and what this plugin recently asked BookGrab for (<see cref="RecentGrabs"/>);
    /// plus BookGrab's status, editions lookup and grab. A catalog failure leaves a section empty, never the
    /// response failing. The author scan behind new releases is kept process-wide for <see cref="NewReleasesTtl"/>;
    /// its decoration is recomputed on every call.
    /// </summary>
    public sealed class BooksDiscoverService
    {
        /// <summary>How long the new-releases author scan is reused.</summary>
        public static readonly TimeSpan NewReleasesTtl = TimeSpan.FromHours(6);

        /// <summary>Consecutive failed author reads after which a scan stops (the catalog is down for now).</summary>
        private const int ScanFailureStop = 3;

        private readonly IBookCatalog _catalog;
        private readonly IBookGrabClient _bookGrab;
        private readonly IAudiobookLibrary _library;
        private readonly RecentGrabs _grabs;
        private readonly Func<DateTimeOffset> _now;
        private readonly IMetrics _metrics;

        private readonly object _gate = new();
        private (DateTimeOffset At, IReadOnlyList<CatalogBook> Books, int Authors)? _scan;

        /// <summary>Initializes a new instance of the <see cref="BooksDiscoverService"/> class.</summary>
        /// <param name="catalog">The book catalog (Hardcover, then Open Library).</param>
        /// <param name="bookGrab">BookGrab.</param>
        /// <param name="library">The Jellyfin side.</param>
        /// <param name="grabs">The recent-grab memory.</param>
        /// <param name="now">The clock.</param>
        /// <param name="metrics">Where grabs and the library size are reported.</param>
        public BooksDiscoverService(IBookCatalog catalog, IBookGrabClient bookGrab, IAudiobookLibrary library, RecentGrabs grabs, Func<DateTimeOffset> now, IMetrics metrics)
        {
            _catalog = catalog;
            _bookGrab = bookGrab;
            _library = library;
            _grabs = grabs;
            _now = now;
            _metrics = metrics;
        }

        /// <summary>The books trending now, decorated.</summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The books.</returns>
        public async Task<DiscoverBooksResult> TrendingAsync(CancellationToken cancellationToken) =>
            Decorate(await _catalog.TrendingAsync(cancellationToken).ConfigureAwait(false));

        /// <summary>The most-read recent releases, decorated (empty without Hardcover).</summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The books.</returns>
        public async Task<DiscoverBooksResult> PopularNewAsync(CancellationToken cancellationToken) =>
            Decorate(await _catalog.PopularNewAsync(cancellationToken).ConfigureAwait(false));

        /// <summary>Search hits, decorated; a blank query asks nothing and answers empty.</summary>
        /// <param name="query">The search text.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The books.</returns>
        public async Task<DiscoverBooksResult> SearchAsync(string? query, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return new DiscoverBooksResult();
            }

            return Decorate(await _catalog.SearchAsync(query.Trim(), cancellationToken).ConfigureAwait(false));
        }

        /// <summary>Recent books by the authors already on Cadence, newest first; the scan is cached process-wide.</summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The books and how many authors were scanned.</returns>
        public async Task<BookNewReleasesResult> NewReleasesAsync(CancellationToken cancellationToken)
        {
            var scan = Fresh() ?? await ScanAsync(cancellationToken).ConfigureAwait(false);
            var library = Library();
            return new BookNewReleasesResult
            {
                Books = BookReleaseWindow.NewestFirst(scan.Books.Select(b => DiscoverBookMapper.Map(b, library, _grabs))),
                Authors = scan.Authors,
            };
        }

        /// <summary>One book with its description, decorated; null when the catalog has no such book.</summary>
        /// <param name="key">The prefixed key (<c>hc:…</c> / <c>ol:…</c>).</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The detail, or null.</returns>
        public async Task<DiscoverBookDetail?> BookAsync(string key, CancellationToken cancellationToken)
        {
            var book = await _catalog.GetAsync(key, cancellationToken).ConfigureAwait(false);
            return book == null ? null : DiscoverBookMapper.Detail(book, Library(), _grabs);
        }

        /// <summary>Whether a book can be added right now, in words.</summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The status.</returns>
        public async Task<BookGrabStatusResult> StatusAsync(CancellationToken cancellationToken)
        {
            if (!_bookGrab.IsConfigured)
            {
                return BookGrabHealth.NotConfigured;
            }

            return BookGrabHealth.From(await _bookGrab.StatusAsync(cancellationToken).ConfigureAwait(false));
        }

        /// <summary>BookGrab's audiobook editions for a title (and author); null when BookGrab is not configured.</summary>
        /// <param name="title">The title.</param>
        /// <param name="author">The author, or null.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The editions (or the error sentence), or null when unconfigured.</returns>
        public async Task<BookEditionsResult?> EditionsAsync(string title, string? author, CancellationToken cancellationToken)
        {
            if (!_bookGrab.IsConfigured)
            {
                return null;
            }

            var query = string.Join(' ', new[] { title, author }.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s!.Trim()));
            return BookEditionMapper.Map(await _bookGrab.SearchAsync(query, cancellationToken).ConfigureAwait(false));
        }

        /// <summary>Asks BookGrab to fetch an edition and, only when it accepts, remembers the book as being added.</summary>
        /// <param name="request">The edition and the book it is for.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The outcome.</returns>
        public async Task<GrabOutcome> GrabAsync(BookGrabRequest request, CancellationToken cancellationToken)
        {
            if (!_bookGrab.IsConfigured)
            {
                return GrabOutcome.NotConfigured();
            }

            var order = new GrabOrder(
                request.TorrentLink,
                GrabSource.Normalize(request.Source, request.TorrentLink),
                request.Title,
                request.Author,
                request.ReleaseTitle);
            var grab = await _bookGrab.GrabAsync(order, cancellationToken).ConfigureAwait(false);
            if (grab.Status != BookGrabStatus.Ok)
            {
                _metrics.Increment(CadenceMetrics.BookGrabs, order.Source, MetricLabels.Lower(GrabStatus.Failed));
                return GrabOutcome.Failed(BookGrabErrorText.Failure(grab.Error));
            }

            _metrics.Increment(CadenceMetrics.BookGrabs, order.Source, MetricLabels.Lower(GrabStatus.Queued));
            _grabs.Record(request.Title, request.Author);
            return GrabOutcome.Queued(grab.Result!);
        }

        private DiscoverBooksResult Decorate(IReadOnlyList<CatalogBook>? books)
        {
            if (books == null)
            {
                return new DiscoverBooksResult();
            }

            var library = Library();
            return new DiscoverBooksResult { Books = books.Select(b => DiscoverBookMapper.Map(b, library, _grabs)).ToList() };
        }

        /// <summary>The library snapshot, its size reported as a gauge each time it is taken.</summary>
        private AudiobookSnapshot Library()
        {
            var snapshot = _library.Snapshot();
            _metrics.SetGauge(CadenceMetrics.BooksInLibrary, snapshot.Count);
            return snapshot;
        }

        private (DateTimeOffset At, IReadOnlyList<CatalogBook> Books, int Authors)? Fresh()
        {
            lock (_gate)
            {
                return _scan is { } s && _now() - s.At < NewReleasesTtl ? s : null;
            }
        }

        private async Task<(DateTimeOffset At, IReadOnlyList<CatalogBook> Books, int Authors)> ScanAsync(CancellationToken cancellationToken)
        {
            var authors = BookReleaseWindow.Authors(Library().AuthorNames);
            var thisYear = _now().UtcDateTime.Year;
            var books = new List<CatalogBook>();
            var failures = 0;
            var scanned = 0;
            foreach (var author in authors)
            {
                var theirs = await _catalog.ByAuthorAsync(author, cancellationToken).ConfigureAwait(false);
                if (theirs == null)
                {
                    // A failed read (Hardcover rate-limited, say). A few in a row means the source is down for
                    // now: stop asking, show what we have, and don't cache it so the next request tries again.
                    if (++failures >= ScanFailureStop)
                    {
                        break;
                    }

                    continue;
                }

                failures = 0;
                scanned++;
                books.AddRange(theirs);
            }

            var scan = (_now(), BookReleaseWindow.Recent(books, thisYear), scanned);
            if (scanned == authors.Count)
            {
                lock (_gate)
                {
                    _scan = scan;
                }
            }

            return scan;
        }
    }
}
