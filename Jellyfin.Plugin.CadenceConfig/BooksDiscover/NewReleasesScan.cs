using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>
    /// The "New from authors on Cadence" scan: every library author's recent books from the catalog, read in
    /// the background and paced for Hardcover's rate limit (about a request a second; each author costs up
    /// to two). One refresh runs at a time; requests only read the last result. A failed author read waits
    /// out the rate-limit hold and moves on; three failures in a row end the refresh early with what was
    /// gathered (<see cref="NewReleasesScanResult.Complete"/> false).
    /// </summary>
    public sealed class NewReleasesScan
    {
        /// <summary>Consecutive failed author reads after which a refresh stops (the catalog is down for now).</summary>
        public const int FailureStop = 3;

        /// <summary>The pause between two authors.</summary>
        public static readonly TimeSpan Pace = TimeSpan.FromSeconds(2);

        private readonly IBookCatalog _catalog;
        private readonly Func<DateTimeOffset> _now;
        private readonly Func<TimeSpan, CancellationToken, Task> _delay;
        private readonly object _gate = new();
        private NewReleasesScanResult? _last;
        private int _running;

        /// <summary>Initializes a new instance of the <see cref="NewReleasesScan"/> class.</summary>
        /// <param name="catalog">The book catalog.</param>
        /// <param name="now">The clock.</param>
        /// <param name="delay">How to wait (tests inject an instant one); null = <see cref="Task.Delay(TimeSpan, CancellationToken)"/>.</param>
        public NewReleasesScan(IBookCatalog catalog, Func<DateTimeOffset> now, Func<TimeSpan, CancellationToken, Task>? delay = null)
        {
            _catalog = catalog;
            _now = now;
            _delay = delay ?? Task.Delay;
        }

        /// <summary>Gets the last refresh's result, or null before the first.</summary>
        public NewReleasesScanResult? Last
        {
            get
            {
                lock (_gate)
                {
                    return _last;
                }
            }
        }

        /// <summary>Gets a value indicating whether a refresh is running right now.</summary>
        public bool Running => Volatile.Read(ref _running) == 1;

        /// <summary>Runs a refresh unless one is already running.</summary>
        /// <param name="authors">The library's author names (alphabetical, capped).</param>
        /// <param name="progress">Progress 0–100, or null.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>True when this call ran the refresh; false when one was already running.</returns>
        public async Task<bool> RefreshAsync(IReadOnlyList<string> authors, IProgress<double>? progress, CancellationToken cancellationToken)
        {
            if (Interlocked.CompareExchange(ref _running, 1, 0) != 0)
            {
                return false;
            }

            try
            {
                var result = await ScanAsync(authors, progress, cancellationToken).ConfigureAwait(false);
                lock (_gate)
                {
                    _last = result;
                }

                progress?.Report(100);
                return true;
            }
            finally
            {
                Volatile.Write(ref _running, 0);
            }
        }

        private async Task<NewReleasesScanResult> ScanAsync(IReadOnlyList<string> authors, IProgress<double>? progress, CancellationToken cancellationToken)
        {
            var thisYear = _now().UtcDateTime.Year;
            var books = new List<CatalogBook>();
            var failures = 0;
            var scanned = 0;
            var complete = true;
            for (var i = 0; i < authors.Count; i++)
            {
                if (i > 0)
                {
                    await _delay(Pace, cancellationToken).ConfigureAwait(false);
                }

                var theirs = await _catalog.ByAuthorAsync(authors[i], cancellationToken).ConfigureAwait(false);
                if (theirs == null)
                {
                    if (++failures >= FailureStop)
                    {
                        complete = false;
                        break;
                    }

                    await _delay(RateLimitPause.Hold, cancellationToken).ConfigureAwait(false);
                    continue;
                }

                failures = 0;
                scanned++;
                books.AddRange(theirs);
                progress?.Report(100.0 * (i + 1) / authors.Count);
            }

            return new NewReleasesScanResult(_now(), BookReleaseWindow.Recent(books, thisYear), scanned, complete);
        }
    }
}
