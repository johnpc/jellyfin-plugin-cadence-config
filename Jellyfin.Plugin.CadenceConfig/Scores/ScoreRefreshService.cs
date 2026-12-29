using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.CadenceConfig.Storyteller;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.CadenceConfig.Scores
{
    /// <summary>
    /// One refresh run: every audiobook in the library, grouped into books the way the client groups them
    /// (<see cref="PartOrder.Books"/>), each stale one (<see cref="ScoreRefreshPlan"/>) resolved through the
    /// providers and stored. Plumbing: the decisions live in the pure classes it calls. One run at a time —
    /// the scheduled task and the dashboard's Refresh button share this instance.
    /// </summary>
    [ExcludeFromCodeCoverage]
    public sealed class ScoreRefreshService
    {
        private readonly JellyfinBooks _books;
        private readonly ScoreResolver _resolver;
        private readonly BookScoreStore _store;
        private readonly ILogger<ScoreRefreshService> _logger;
        private int _running;

        /// <summary>Initializes a new instance of the <see cref="ScoreRefreshService"/> class.</summary>
        /// <param name="books">Jellyfin audiobook plumbing.</param>
        /// <param name="resolver">Asks the providers.</param>
        /// <param name="store">Where verdicts live.</param>
        /// <param name="logger">The logger.</param>
        public ScoreRefreshService(JellyfinBooks books, ScoreResolver resolver, BookScoreStore store, ILogger<ScoreRefreshService> logger)
        {
            _books = books;
            _resolver = resolver;
            _store = store;
            _logger = logger;
        }

        /// <summary>Gets a value indicating whether a run is in progress.</summary>
        public bool Running => Volatile.Read(ref _running) == 1;

        /// <summary>The title a book is searched by: its shared Album tag, else the anchor file's name.</summary>
        /// <param name="anchor">The book's first part.</param>
        /// <returns>The title.</returns>
        public static string TitleOf(PartInfo anchor) => string.IsNullOrWhiteSpace(anchor.Album) ? anchor.Name : anchor.Album!;

        /// <summary>Runs a refresh now unless one is already running.</summary>
        /// <param name="progress">Progress 0–100.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>True when a run happened; false when one was already in progress.</returns>
        public async Task<bool> RunAsync(IProgress<double>? progress, CancellationToken cancellationToken)
        {
            if (!Begin())
            {
                return false;
            }

            try
            {
                await RunCoreAsync(progress, cancellationToken).ConfigureAwait(false);
                return true;
            }
            finally
            {
                End();
            }
        }

        /// <summary>Starts a run in the background (the dashboard's Refresh button) and returns at once. The slot is
        /// claimed HERE, before the task is queued, so a 202 always means a run is really under way.</summary>
        /// <returns>True when a run was started; false when one was already in progress.</returns>
        public bool StartInBackground()
        {
            if (!Begin())
            {
                return false;
            }

            _ = Task.Run(async () =>
            {
                try
                {
                    await RunCoreAsync(null, CancellationToken.None).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Book scores: background refresh failed.");
                }
                finally
                {
                    End();
                }
            });
            return true;
        }

        private bool Begin() => Interlocked.CompareExchange(ref _running, 1, 0) == 0;

        private void End() => Volatile.Write(ref _running, 0);

        private async Task RunCoreAsync(IProgress<double>? progress, CancellationToken cancellationToken)
        {
            var grouped = PartOrder.Books(_books.AllParts());
            var now = DateTimeOffset.UtcNow;
            var stale = grouped.Where(g => ScoreRefreshPlan.ShouldRefresh(_store.Get(g.Anchor.ItemId), now, TitleOf(g.Anchor), _books.AuthorOf(g.Anchor.ItemId) ?? string.Empty)).ToList();
            _logger.LogInformation("Book scores: {Books} book(s), {Stale} to look up.", grouped.Count, stale.Count);

            var done = 0;
            foreach (var (anchor, parts) in stale)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var title = TitleOf(anchor);
                var author = _books.AuthorOf(anchor.ItemId) ?? string.Empty;
                var partIds = parts.Select(p => p.ItemId).ToList();
                var verdict = await _resolver.ResolveAsync(anchor.ItemId, partIds, title, author, cancellationToken).ConfigureAwait(false);
                _store.Upsert(verdict);
                done++;
                progress?.Report(done * 100.0 / Math.Max(1, stale.Count));
            }

            _store.CompleteRun(grouped.Select(g => g.Anchor.ItemId), DateTimeOffset.UtcNow);
            var all = _store.All();
            _logger.LogInformation(
                "Book scores: done — {Matched} matched, {Unmatched} unmatched, {Errors} errored.",
                all.Count(b => b.State == MatchState.Matched),
                all.Count(b => b.State == MatchState.Unmatched),
                all.Count(b => b.State == MatchState.Error));
        }
    }
}
