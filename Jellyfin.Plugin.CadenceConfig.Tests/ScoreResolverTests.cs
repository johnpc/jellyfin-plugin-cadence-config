using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Metrics;
using Jellyfin.Plugin.CadenceConfig.Scores;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class ScoreResolverTests
    {
        private static readonly DateTimeOffset Now = new(2026, 12, 28, 0, 0, 0, TimeSpan.Zero);
        private static readonly string[] Parts = { "p1", "p2" };

        private static ScoreCandidate Hit(string title, string author, int count = 10) => new(title, new[] { author }, 4.0, count, "https://x/" + title);

        private static (IScoreProvider, ScoreThrottle) With(FakeProvider p) => (p, new ScoreThrottle(TimeSpan.Zero, () => Now, (_, _) => Task.CompletedTask));

        private static Task<BookScore> Resolve(params FakeProvider[] providers)
        {
            var list = new List<(IScoreProvider, ScoreThrottle)>();
            foreach (var p in providers)
            {
                list.Add(With(p));
            }

            return new ScoreResolver(list, () => Now, NullMetrics.Instance).ResolveAsync("anchor", Parts, "Beloved", "Toni Morrison", CancellationToken.None);
        }

        [Fact]
        public async Task TheFirstProviderWithAConfidentMatchWins()
        {
            var hardcover = new FakeProvider(ScoreSource.Hardcover) { Hits = new[] { Hit("Beloved", "Toni Morrison", 500) with { SeriesName = "Saga", SeriesPosition = 1.5 } } };
            var openLibrary = new FakeProvider(ScoreSource.OpenLibrary) { Hits = new[] { Hit("Beloved", "Toni Morrison", 90) } };

            var verdict = await Resolve(hardcover, openLibrary);
            verdict.SeriesName.Should().Be("Saga");
            verdict.SeriesPosition.Should().Be(1.5);

            verdict.State.Should().Be(MatchState.Matched);
            verdict.Source.Should().Be(ScoreSource.Hardcover);
            verdict.Count.Should().Be(500);
            verdict.BookKey.Should().Be("anchor");
            verdict.PartIds.Should().Equal(Parts);
            verdict.Title.Should().Be("Beloved");
            verdict.Author.Should().Be("Toni Morrison");
            verdict.Url.Should().Be("https://x/Beloved");
            verdict.FetchedAt.Should().Be(Now);
            verdict.LastError.Should().BeNull();
            verdict.MatcherVersion.Should().Be(ScoreMatcher.Version);
            openLibrary.Calls.Should().Be(0, "no need to ask the fallback");
        }

        [Fact]
        public async Task AsksByTitleFirst_ThenTitleAndAuthor_ThenGivesUpOnTheProvider()
        {
            var hardcover = new FakeProvider(ScoreSource.Hardcover) { Hits = Array.Empty<ScoreCandidate>(), HitsWithAuthor = new[] { Hit("Beloved", "Toni Morrison", 30) } };

            var verdict = await Resolve(hardcover);

            verdict.State.Should().Be(MatchState.Matched);
            hardcover.Queries.Should().Equal(string.Empty, "Toni Morrison");

            var miss = new FakeProvider(ScoreSource.Hardcover);
            (await Resolve(miss)).State.Should().Be(MatchState.Unmatched);
            miss.Queries.Should().Equal(string.Empty, "Toni Morrison");
        }

        [Fact]
        public async Task SearchesWithTheCleanedTitle_ButMatchesTheOriginal()
        {
            var provider = new FakeProvider(ScoreSource.OpenLibrary) { Hits = new[] { Hit("Harry Potter and the Sorcerer's Stone", "J.K. Rowling", 900) } };
            var resolver = new ScoreResolver(new[] { With(provider) }, () => Now, NullMetrics.Instance);

            var verdict = await resolver.ResolveAsync("a", Parts, "Harry Potter and the Sorcerer's Stone, Book 1", "J.K. Rowling", CancellationToken.None);

            verdict.State.Should().Be(MatchState.Matched);
            verdict.Title.Should().Be("Harry Potter and the Sorcerer's Stone, Book 1", "the stored title is the library's");
            provider.Titles.Should().Equal("Harry Potter and the Sorcerer's Stone");
        }

        [Fact]
        public async Task StopsAtTheTitleOnlyPageWhenItMatchesWell()
        {
            var hardcover = new FakeProvider(ScoreSource.Hardcover) { Hits = new[] { Hit("Beloved", "Toni Morrison") } };

            await Resolve(hardcover);

            hardcover.Queries.Should().Equal(string.Empty);
        }

        [Fact]
        public async Task AThinMatchKeepsSearching_AndTheBetterRatedRecordOfTheSameWorkWins()
        {
            // Page 1 (title only) has the exact title with 3 readers; page 2 (title + author) has the subtitled record with 74.
            var hardcover = new FakeProvider(ScoreSource.Hardcover)
            {
                Hits = new[] { Hit("I Can't Make This Up", "Kevin Hart", 3) },
                HitsWithAuthor = new[] { Hit("I Can't Make This Up: Life Lessons", "Kevin Hart", 74) },
            };
            var resolver = new ScoreResolver(new[] { With(hardcover) }, () => Now, NullMetrics.Instance);

            var verdict = await resolver.ResolveAsync("a", Parts, "I Can't Make This Up", "Kevin Hart", CancellationToken.None);

            verdict.Count.Should().Be(74);
            hardcover.Queries.Should().Equal(string.Empty, "Kevin Hart");
            ScoreMatcher.ThinCount.Should().Be(10);
        }

        [Fact]
        public async Task AThinMatchIsStillAMatchWhenNothingBetterTurnsUp()
        {
            var hardcover = new FakeProvider(ScoreSource.Hardcover) { Hits = new[] { Hit("Beloved", "Toni Morrison", 2) } };

            var verdict = await Resolve(hardcover);

            verdict.State.Should().Be(MatchState.Matched);
            verdict.Count.Should().Be(2);
            hardcover.Queries.Should().Equal(new[] { string.Empty, "Toni Morrison" }, "every query was tried before settling for the thin record");
        }

        [Fact]
        public async Task FallsBackWhenTheFirstProviderHasNoConfidentMatch()
        {
            var hardcover = new FakeProvider(ScoreSource.Hardcover) { Hits = new[] { Hit("Beloved", "Someone Else") } };
            var openLibrary = new FakeProvider(ScoreSource.OpenLibrary) { Hits = new[] { Hit("Beloved", "Toni Morrison") } };

            (await Resolve(hardcover, openLibrary)).Source.Should().Be(ScoreSource.OpenLibrary);
        }

        [Fact]
        public async Task SkipsAnUnconfiguredProvider()
        {
            var hardcover = new FakeProvider(ScoreSource.Hardcover) { Configured = false, Hits = new[] { Hit("Beloved", "Toni Morrison") } };
            var openLibrary = new FakeProvider(ScoreSource.OpenLibrary);

            (await Resolve(hardcover, openLibrary)).State.Should().Be(MatchState.Unmatched);
            hardcover.Calls.Should().Be(0);
        }

        [Fact]
        public async Task AFailedProviderIsAnError_UnlessALaterOneMatches()
        {
            var failing = new FakeProvider(ScoreSource.Hardcover) { Failure = new ScoreProviderException("boom") };

            var error = await Resolve(failing, new FakeProvider(ScoreSource.OpenLibrary));
            error.State.Should().Be(MatchState.Error);
            error.LastError.Should().Be("Hardcover: boom", "the dashboard shows why, so a bad token is diagnosable");
            (await Resolve(failing, new FakeProvider(ScoreSource.OpenLibrary) { Hits = new[] { Hit("Beloved", "Toni Morrison") } })).State.Should().Be(MatchState.Matched);
        }

        [Fact]
        public async Task A429PenalizesThatProviderOnly()
        {
            var delays = new List<TimeSpan>();
            var throttle = new ScoreThrottle(TimeSpan.Zero, () => Now, (span, _) =>
            {
                delays.Add(span);
                return Task.CompletedTask;
            });
            var limited = new FakeProvider(ScoreSource.Hardcover) { Failure = new ScoreProviderException("slow down", TimeSpan.FromSeconds(30)) };
            var resolver = new ScoreResolver(new[] { (limited as IScoreProvider, throttle) }, () => Now, NullMetrics.Instance);

            (await resolver.ResolveAsync("a", Parts, "Beloved", "Toni Morrison", CancellationToken.None)).State.Should().Be(MatchState.Error);
            await throttle.WaitAsync(CancellationToken.None);

            delays.Should().Equal(TimeSpan.FromSeconds(30));
        }

        [Fact]
        public async Task EveryProviderVerdictIsCounted_ByProviderAndOutcome()
        {
            var metrics = new MetricsRegistry(CadenceMetrics.All);
            var throttled = new FakeProvider(ScoreSource.Hardcover) { Failure = new ScoreProviderException("slow down", TimeSpan.FromSeconds(30)) };
            var matched = new FakeProvider(ScoreSource.OpenLibrary) { Hits = new[] { Hit("Beloved", "Toni Morrison") } };
            await new ScoreResolver(new[] { With(throttled), With(matched) }, () => Now, metrics).ResolveAsync("a", Parts, "Beloved", "Toni Morrison", CancellationToken.None);

            var broken = new FakeProvider(ScoreSource.Hardcover) { Failure = new ScoreProviderException("boom") };
            var miss = new FakeProvider(ScoreSource.OpenLibrary);
            await new ScoreResolver(new[] { With(broken), With(miss) }, () => Now, metrics).ResolveAsync("b", Parts, "Nothing", string.Empty, CancellationToken.None);

            var text = metrics.Render();
            text.Should().Contain("cadence_score_refreshes_total{provider=\"hardcover\",outcome=\"throttled\"} 1")
                .And.Contain("cadence_score_refreshes_total{provider=\"openlibrary\",outcome=\"matched\"} 1")
                .And.Contain("cadence_score_refreshes_total{provider=\"hardcover\",outcome=\"error\"} 1")
                .And.Contain("cadence_score_refreshes_total{provider=\"openlibrary\",outcome=\"unmatched\"} 1");
        }

        [Fact]
        public async Task CancellationStopsTheRun()
        {
            using var cts = new CancellationTokenSource();
            cts.Cancel();
            var resolver = new ScoreResolver(new[] { With(new FakeProvider(ScoreSource.OpenLibrary)) }, () => Now, NullMetrics.Instance);

            await resolver.Invoking(r => r.ResolveAsync("a", Parts, "B", "A", cts.Token)).Should().ThrowAsync<OperationCanceledException>();
        }

        private sealed class FakeProvider : IScoreProvider
        {
            public FakeProvider(ScoreSource source)
            {
                Source = source;
            }

            public ScoreSource Source { get; }

            public bool Configured { get; init; } = true;

            public IReadOnlyList<ScoreCandidate> Hits { get; init; } = Array.Empty<ScoreCandidate>();

            public ScoreProviderException? Failure { get; init; }

            public int Calls { get; private set; }

            public bool IsConfigured => Configured;

            public List<string> Queries { get; } = new();

            public List<string> Titles { get; } = new();

            /// <summary>Hits served only to the title + author query (null = same hits for both).</summary>
            public IReadOnlyList<ScoreCandidate>? HitsWithAuthor { get; init; }

            public Task<IReadOnlyList<ScoreCandidate>> SearchAsync(string title, string author, CancellationToken cancellationToken)
            {
                Calls++;
                Queries.Add(author);
                Titles.Add(title);
                if (Failure != null)
                {
                    return Task.FromException<IReadOnlyList<ScoreCandidate>>(Failure);
                }

                return Task.FromResult(author.Length > 0 && HitsWithAuthor != null ? HitsWithAuthor : Hits);
            }
        }
    }
}
