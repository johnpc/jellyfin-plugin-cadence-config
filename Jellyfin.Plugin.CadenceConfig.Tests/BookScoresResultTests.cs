using System;
using System.Text.Json;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Scores;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class BookScoresResultTests
    {
        private static BookScore Book(string key, MatchState state, ScoreSource? source, params string[] parts) =>
            new() { BookKey = key, PartIds = parts, Title = key, State = state, Source = source, Rating = 4.3333, Count = 12345, Url = "https://x/" + key, SeriesName = source == ScoreSource.Hardcover ? "Saga" : null, SeriesPosition = source == ScoreSource.Hardcover ? 2.5 : null };

        [Fact]
        public void From_ExpandsMatchedBooksToTheirParts_AndSkipsTheRest()
        {
            var when = new DateTimeOffset(2026, 12, 28, 0, 0, 0, TimeSpan.Zero);
            var result = BookScoresResult.From(
                new[]
                {
                    Book("multi", MatchState.Matched, ScoreSource.Hardcover, "p1", "p2"),
                    Book("single", MatchState.Matched, ScoreSource.OpenLibrary),
                    Book("miss", MatchState.Unmatched, null, "p9"),
                    Book("err", MatchState.Error, null, "p8"),
                },
                when);

            result.UpdatedAt.Should().Be(when);
            result.Scores.Should().HaveCount(3);
            result.Scores[0].Should().BeEquivalentTo(new BookScoreEntry { ItemId = "p1", Rating = 4.33, Count = 12345, Source = "hardcover", Url = "https://x/multi", SeriesName = "Saga", SeriesPosition = 2.5 });
            result.Scores[1].ItemId.Should().Be("p2");
            result.Scores[2].Should().BeEquivalentTo(new BookScoreEntry { ItemId = "single", Rating = 4.33, Count = 12345, Source = "openlibrary", Url = "https://x/single" }, "a book with no part list is keyed by its anchor");
        }

        [Fact]
        public void SerialisesWithPascalCaseWireNames()
        {
            var json = JsonSerializer.Serialize(BookScoresResult.From(new[] { Book("k", MatchState.Matched, ScoreSource.Hardcover, "p") }, null));

            json.Should().Contain("\"UpdatedAt\":null").And.Contain("\"ItemId\":\"p\"").And.Contain("\"Source\":\"hardcover\"")
                .And.Contain("\"SeriesName\":\"Saga\"").And.Contain("\"SeriesPosition\":2.5");
            JsonSerializer.Serialize(BookScoresResult.From(new[] { Book("k", MatchState.Matched, ScoreSource.OpenLibrary, "p") }, null))
                .Should().Contain("\"SeriesName\":null").And.Contain("\"SeriesPosition\":null", "Open Library knows no series");
        }

        [Fact]
        public void Status_CountsAndListsTitles()
        {
            var status = ScoreStatusResult.From(
                new[]
                {
                    Book("Zeta", MatchState.Matched, ScoreSource.Hardcover),
                    Book("Alpha", MatchState.Matched, ScoreSource.OpenLibrary),
                    Book("Missing B", MatchState.Unmatched, null),
                    Book("missing a", MatchState.Unmatched, null),
                    Book("Broken", MatchState.Error, null),
                    new BookScore { Title = "Also broken", State = MatchState.Error, LastError = "Hardcover: Hardcover returned 401" },
                },
                null,
                running: true,
                hardcoverConfigured: true);

            status.Matched.Should().Be(2);
            status.FromHardcover.Should().Be(1);
            status.Unmatched.Should().Equal("missing a", "Missing B");
            status.Errors.Should().Equal("Also broken — Hardcover: Hardcover returned 401", "Broken");
            status.Running.Should().BeTrue();
            status.HardcoverConfigured.Should().BeTrue();
            status.LastRun.Should().BeNull();
        }
    }
}
