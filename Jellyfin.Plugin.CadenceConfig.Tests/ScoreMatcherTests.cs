using System;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Scores;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class ScoreMatcherTests
    {
        private static ScoreCandidate Hit(string title, string author, double? rating = 4.2, int count = 100) =>
            new(title, author.Length == 0 ? Array.Empty<string>() : new[] { author }, rating, count, "https://x/" + title);

        [Fact]
        public void Pick_TakesTheExactTitleByTheSameAuthor()
        {
            var hits = new[] { Hit("The Martian: Classroom Edition", "Andy Weir", 4.1, 50), Hit("The Martian", "Andy Weir", 4.4, 9000), Hit("The Martian", "Someone Else", 4.9, 5) };

            ScoreMatcher.Pick("The Martian", "Andy Weir", hits)!.Count.Should().Be(9000);
        }

        [Fact]
        public void Pick_RefusesASimilarTitleByAnotherAuthor()
        {
            ScoreMatcher.Pick("Beloved", "Toni Morrison", new[] { Hit("Beloved", "Someone Else") }).Should().BeNull();
        }

        [Fact]
        public void Pick_MatchesThroughASeriesSuffixAndSubtitle()
        {
            var hits = new[] { Hit("A Drop of Corruption", "Robert Jackson Bennett", 4.3, 1200) };

            ScoreMatcher.Pick("A Drop of Corruption: An Ana and Din Mystery (Shadow of the Leviathan, Book 2)", "Robert Jackson Bennett", hits)
                .Should().NotBeNull();
        }

        [Fact]
        public void Pick_AcceptsASubtitleOnlyTheCatalogueCarries()
        {
            var hits = new[] { Hit("All Quiet on the Western Front: A Novel", "Erich Maria Remarque") };

            ScoreMatcher.Pick("All Quiet on the Western Front", "Erich Maria Remarque", hits).Should().NotBeNull();
        }

        [Fact]
        public void Pick_RefusesAShortTitleThatMerelyPrefixesAnother()
        {
            // "Dune" vs "Dune Messiah": one word, under 8 chars — a prefix is not a match.
            ScoreMatcher.Pick("Dune", "Frank Herbert", new[] { Hit("Dune Messiah", "Frank Herbert") }).Should().BeNull();
            ScoreMatcher.Pick("Dune", "Frank Herbert", new[] { Hit("Dune", "Frank Herbert") }).Should().NotBeNull();
        }

        [Fact]
        public void Pick_PrefersTheExactTitleOverAPrefixMatch()
        {
            var hits = new[] { Hit("The Martian: Classroom Edition", "Andy Weir", 4.0, 99999), Hit("The Martian", "Andy Weir", 4.4, 10) };

            ScoreMatcher.Pick("The Martian", "Andy Weir", hits)!.Title.Should().Be("The Martian");
        }

        [Fact]
        public void Pick_IgnoresHitsWithoutRatings()
        {
            var hits = new[] { Hit("Beloved", "Toni Morrison", null, 0), Hit("Beloved", "Toni Morrison", 0, 0) };

            ScoreMatcher.Pick("Beloved", "Toni Morrison", hits).Should().BeNull();
        }

        [Fact]
        public void Pick_WithoutALibraryAuthor_NeedsAnExactTitle()
        {
            ScoreMatcher.Pick("Beloved", string.Empty, new[] { Hit("Beloved", "Toni Morrison") }).Should().NotBeNull();
            ScoreMatcher.Pick("Beloved", null, new[] { Hit("Beloved: A Novel", "Toni Morrison") }).Should().BeNull();
        }

        [Fact]
        public void Pick_MatchesAnyCoAuthorSurname()
        {
            var hits = new[] { Hit("Abundance", "Derek Thompson") };

            ScoreMatcher.Pick("Abundance", "Ezra Klein, Derek Thompson", hits).Should().BeNull("the FIRST library author is the one compared");
            ScoreMatcher.Pick("Abundance", "Ezra Klein", new[] { new ScoreCandidate("Abundance", new[] { "Ezra Klein", "Derek Thompson" }, 4.0, 10, "u") }).Should().NotBeNull();
        }

        [Fact]
        public void Pick_IsCaseAndPunctuationInsensitive()
        {
            ScoreMatcher.Pick("death's end", "CIXIN LIU", new[] { Hit("Death’s End", "Cixin Liu") }).Should().NotBeNull();
        }

        [Fact]
        public void TitleScore_IsZeroForAnEmptyCandidate()
        {
            ScoreMatcher.TitleScore(new[] { "beloved" }, "   ").Should().Be(0);
        }

        [Theory]
        [InlineData("Summary and Analysis of Project Hail Mary by Andy Weir", "project hail mary", "weir", true)]
        [InlineData("Toni Morrison's Beloved", "beloved", "morrison", true)]
        [InlineData("Study Guide to All Quiet on the Western Front", "all quiet on the western front", "remarque", true)]
        [InlineData("Project Hail Mary", "project hail mary", "weir", false)]
        [InlineData("A Summary of Our Days", "summary of our days", "x", false)]
        [InlineData("Beloved", "beloved", "", false)]
        public void IsDerivative_FlagsCommentaryTitles(string candidate, string libraryKey, string surname, bool expected)
        {
            ScoreMatcher.IsDerivative(libraryKey, surname, candidate).Should().Be(expected);
        }

        [Fact]
        public void Pick_RefusesACommentaryEvenWhenTheTitleWouldPrefixMatch()
        {
            // "Beloved" vs "Beloved: A Study Guide" by someone citing Morrison as an author.
            var hits = new[] { new ScoreCandidate("Beloved: A Study Guide", new[] { "Toni Morrison", "Some Editor" }, 4.9, 50, "u") };

            ScoreMatcher.Pick("Beloved", "Toni Morrison", hits).Should().BeNull();
        }
    }
}
