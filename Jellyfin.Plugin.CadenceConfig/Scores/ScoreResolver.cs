using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.CadenceConfig.Metrics;

namespace Jellyfin.Plugin.CadenceConfig.Scores
{
    /// <summary>
    /// Asks the providers, in order, for one book and returns the verdict: the first provider with a
    /// confident, rated match wins; when every configured provider misses the book is unmatched; a
    /// provider failure (network, 429) is an error unless a later provider still matches. Each provider
    /// is asked by title alone first — appending the author makes catalogue search rank commentary that
    /// NAMES the author ("Toni Morrison's Beloved") above the book — and by title + author only when the
    /// first page had no confident match. Each provider has its own throttle. No Jellyfin here.
    /// </summary>
    public sealed class ScoreResolver
    {
        private readonly IReadOnlyList<(IScoreProvider Provider, ScoreThrottle Throttle)> _providers;
        private readonly Func<DateTimeOffset> _clock;
        private readonly IMetrics _metrics;

        /// <summary>Initializes a new instance of the <see cref="ScoreResolver"/> class.</summary>
        /// <param name="providers">The providers in preference order, each with its throttle.</param>
        /// <param name="clock">Supplies the current time.</param>
        /// <param name="metrics">Where each provider's verdict is counted.</param>
        public ScoreResolver(IReadOnlyList<(IScoreProvider Provider, ScoreThrottle Throttle)> providers, Func<DateTimeOffset> clock, IMetrics metrics)
        {
            _providers = providers;
            _clock = clock;
            _metrics = metrics;
        }

        /// <summary>Resolves one book.</summary>
        /// <param name="bookKey">The anchor item id.</param>
        /// <param name="partIds">Every part's item id.</param>
        /// <param name="title">The library title.</param>
        /// <param name="author">The library author, or empty.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The verdict, stamped now.</returns>
        public async Task<BookScore> ResolveAsync(string bookKey, IReadOnlyList<string> partIds, string title, string author, CancellationToken cancellationToken)
        {
            string? lastError = null;
            foreach (var (provider, throttle) in _providers.Where(p => p.Provider.IsConfigured))
            {
                try
                {
                    var match = await MatchAsync(provider, throttle, title, author, cancellationToken).ConfigureAwait(false);
                    Count(provider, match != null ? "matched" : "unmatched");
                    if (match != null)
                    {
                        return Verdict(bookKey, partIds, title, author, MatchState.Matched, provider.Source, match, null);
                    }
                }
                catch (ScoreProviderException ex)
                {
                    lastError = $"{provider.Source}: {ex.Message}";
                    Count(provider, ex.RetryAfter != null ? "throttled" : "error");
                    if (ex.RetryAfter != null)
                    {
                        throttle.Penalize(ScoreThrottle.BackoffFor(ex.RetryAfter));
                    }
                }
            }

            return Verdict(bookKey, partIds, title, author, lastError != null ? MatchState.Error : MatchState.Unmatched, null, null, lastError);
        }

        /// <summary>One provider's best confident hit. Queries, in order: the cleaned title; the cleaned title + author; and when
        /// the title carries a long subtitle ("Guns, Germs and Steel: The Fate of Human Societies"), the bare head, then the head +
        /// author — catalogues often index only the head. Hits accumulate across queries; the search stops at the first page that
        /// yields a match with at least <see cref="ScoreMatcher.ThinCount"/> ratings, otherwise runs every query and picks over them all.</summary>
        private static async Task<ScoreCandidate?> MatchAsync(IScoreProvider provider, ScoreThrottle throttle, string title, string author, CancellationToken cancellationToken)
        {
            var searchTitle = TitleNormalizer.SearchTitle(title, author);
            var head = TitleNormalizer.HeadText(title, author);
            var titles = new List<string> { searchTitle };
            if (head.Length > 0 && !string.Equals(head, searchTitle, StringComparison.OrdinalIgnoreCase) && TitleNormalizer.Normalize(head).Length >= 6)
            {
                titles.Add(head);
            }

            var authors = string.IsNullOrWhiteSpace(author) ? new[] { string.Empty } : new[] { string.Empty, FirstAuthor(author) };
            var seen = new List<ScoreCandidate>();
            ScoreCandidate? match = null;
            foreach (var queryTitle in titles)
            {
                foreach (var queryAuthor in authors)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    await throttle.WaitAsync(cancellationToken).ConfigureAwait(false);
                    var hits = await provider.SearchAsync(queryTitle, queryAuthor, cancellationToken).ConfigureAwait(false);
                    seen.AddRange(hits.Where(h => !seen.Any(x => x.Url == h.Url)));
                    match = ScoreMatcher.Pick(title, author, seen);
                    if (match != null && match.Count >= ScoreMatcher.ThinCount)
                    {
                        return match;
                    }
                }
            }

            return match;
        }

        private static string FirstAuthor(string author)
        {
            var names = LibraryAuthors.Names(author);
            return names.Count == 0 ? author : names[0];
        }

        private void Count(IScoreProvider provider, string outcome) =>
            _metrics.Increment(CadenceMetrics.ScoreRefreshes, MetricLabels.Lower(provider.Source), outcome);

        private BookScore Verdict(string bookKey, IReadOnlyList<string> partIds, string title, string author, MatchState state, ScoreSource? source, ScoreCandidate? match, string? lastError)
        {
            return new BookScore
            {
                BookKey = bookKey,
                PartIds = partIds,
                Title = title,
                Author = author,
                State = state,
                Source = source,
                Rating = match?.Rating ?? 0,
                Count = match?.Count ?? 0,
                Url = match?.Url ?? string.Empty,
                SeriesName = match?.SeriesName,
                SeriesPosition = match?.SeriesPosition,
                LastError = lastError,
                MatcherVersion = ScoreMatcher.Version,
                FetchedAt = _clock(),
            };
        }
    }
}
