using System;
using System.IO;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Scores;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public sealed class BookScoreStoreTests : IDisposable
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "cadence-scores-" + Guid.NewGuid().ToString("N"));

        private string File => Path.Combine(_dir, "nested", "book-scores.json");

        private static BookScore Score(string key, MatchState state, string title = "T") =>
            new() { BookKey = key, Title = title, State = state, Source = ScoreSource.OpenLibrary, Rating = 4, Count = 2, FetchedAt = DateTimeOffset.UnixEpoch };

        public void Dispose()
        {
            if (Directory.Exists(_dir))
            {
                Directory.Delete(_dir, recursive: true);
            }
        }

        [Fact]
        public void StartsEmpty_AndRoundTripsThroughTheFile()
        {
            var store = new BookScoreStore(File);
            store.All().Should().BeEmpty();
            store.LastRun.Should().BeNull();
            store.Get("a").Should().BeNull();

            store.Upsert(Score("a", MatchState.Matched, "Alpha"));
            store.Upsert(Score("a", MatchState.Unmatched, "Alpha"));
            store.Upsert(Score("b", MatchState.Error, "Beta"));
            var finished = new DateTimeOffset(2026, 12, 28, 1, 2, 3, TimeSpan.Zero);
            store.CompleteRun(new[] { "a", "b" }, finished);

            var reloaded = new BookScoreStore(File);
            reloaded.Get("a")!.State.Should().Be(MatchState.Unmatched);
            reloaded.Get("A")!.Title.Should().Be("Alpha", "keys are case-insensitive");
            reloaded.All().Should().HaveCount(2);
            reloaded.LastRun.Should().Be(finished);
            System.IO.File.Exists(File + ".tmp").Should().BeFalse();
        }

        [Fact]
        public void CompleteRun_DropsBooksThatLeftTheLibrary()
        {
            var store = new BookScoreStore(File);
            store.Upsert(Score("a", MatchState.Matched));
            store.Upsert(Score("gone", MatchState.Matched));

            store.CompleteRun(new[] { "a" }, DateTimeOffset.UtcNow);

            store.All().Should().ContainSingle(b => b.BookKey == "a");
        }

        [Fact]
        public void ACorruptFile_ReadsAsEmpty()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(File)!);
            System.IO.File.WriteAllText(File, "{ not json");

            var store = new BookScoreStore(File);

            store.All().Should().BeEmpty();
            store.LastRun.Should().BeNull();
            store.Upsert(Score("a", MatchState.Matched));
            new BookScoreStore(File).All().Should().HaveCount(1);
        }
    }
}
