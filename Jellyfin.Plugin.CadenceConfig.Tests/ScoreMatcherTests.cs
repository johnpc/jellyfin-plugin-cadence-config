using System;
using System.Linq;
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
            // "Dune" vs "Dune Messiah": one word, under 6 letters — a prefix is not a match.
            ScoreMatcher.Pick("Dune", "Frank Herbert", new[] { Hit("Dune Messiah", "Frank Herbert") }).Should().BeNull();
            ScoreMatcher.Pick("Dune", "Frank Herbert", new[] { Hit("Dune", "Frank Herbert") }).Should().NotBeNull();
            // A hit SHORTER than the library title never matches by prefix — it is the series or a parent work.
            ScoreMatcher.Pick("Harry Potter and the Sorcerer's Stone", "J.K. Rowling", new[] { Hit("Harry Potter", "J.K. Rowling", 4.5, 9000) }).Should().BeNull();
            // …and a LONGER hit that merely continues the library title is another work, not a subtitle.
            ScoreMatcher.Pick("Harry Potter", "J.K. Rowling", new[] { Hit("Harry Potter and the Philosopher's Stone", "J.K. Rowling", 4.2, 1133) }).Should().BeNull();
            // "Beloved: A Novel" → the head "beloved" is six letters and the tail is a blurb: allowed.
            ScoreMatcher.Pick("Beloved: A Novel", "Toni Morrison", new[] { Hit("Beloved", "Toni Morrison") }).Should().NotBeNull();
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
            ScoreMatcher.TitleScore(TitleNormalizer.Keys("Beloved"), "   ").Should().Be(0);
            ScoreMatcher.TitleScore(TitleNormalizer.Keys(" "), "Beloved").Should().Be(0);
        }

        [Fact]
        public void TitleScore_RanksWholeTitleOverTailOverHeadOverPrefix()
        {
            var keys = TitleNormalizer.Keys("The Wheel of Time: The Eye of the World");
            ScoreMatcher.TitleScore(keys, "The Wheel of Time: The Eye of the World").Should().Be(1.0);
            ScoreMatcher.TitleScore(keys, "The Eye of the World (The Wheel of Time, Book 1)").Should().Be(0.9);
            ScoreMatcher.TitleScore(keys, "The Wheel of Time").Should().Be(0, "the tail is a book, so the head is the series — never a stand-in");
            ScoreMatcher.TitleScore(keys, "The Wheel of Time: The Eye of the World: Deluxe Edition").Should().Be(0, "a hit's head is its part before the FIRST separator; two-level titles stay conservative");
            ScoreMatcher.TitleScore(TitleNormalizer.Keys("All Quiet on the Western Front"), "All Quiet on the Western Front: A Novel").Should().Be(0.8);
            ScoreMatcher.TitleScore(TitleNormalizer.Keys("The Fellowship of the Ring"), "The Fellowship of the Ring, Being the First Part of The Lord of the Rings").Should().Be(0.8);
            ScoreMatcher.TitleScore(TitleNormalizer.Keys("A Drop of Corruption: An Ana and Din Mystery"), "A Drop of Corruption").Should().Be(0.85);
        }

        /// <summary>Reproduced live against Open Library by the first judge: the head "wheel of time" used to prefix-match the
        /// omnibus (3.0 from ONE reader) while the real book sat in the same page.</summary>
        [Fact]
        public void Pick_WheelOfTime_TakesTheRealBook_NotTheOmnibus()
        {
            var hits = new[]
            {
                new ScoreCandidate("The Wheel of Time: Eye of the World, the Great Hunt, the Dragon Reborn, the Shadow Rising, the Fires of Heaven, Lord of Chaos, a Crown of Swords, the Path of Daggers", new[] { "Robert Jordan" }, 3.0, 1, "u/omnibus"),
                new ScoreCandidate("The Wheel of Time", new[] { "Robert Jordan" }, 4.2, 40, "u/series"),
                new ScoreCandidate("The Eye of the World (The Wheel of Time, Book 1)", new[] { "Robert Jordan" }, 4.18, 420, "u/eotw"),
            };

            var pick = ScoreMatcher.Pick("The Wheel of Time: The Eye of the World", "Robert Jordan", hits);

            pick!.Url.Should().Be("u/eotw");
            ScoreMatcher.Pick("The Wheel of Time: The Eye of the World", "Robert Jordan", hits.Take(2)).Should().BeNull("the omnibus has one rating and the series page is not the book");
        }

        [Fact]
        public void Pick_ASeriesHeadNeverInheritsAnotherBookOfTheSeries()
        {
            // "Dune: House Atreides" (Brian Herbert) must not take Frank Herbert's "Dune": a 4-letter head is not substantial.
            ScoreMatcher.Pick("Dune: House Atreides", "Brian Herbert", new[] { Hit("Dune", "Frank Herbert", 90000) }).Should().BeNull();
            // The whole title wins over the head when both are present.
            var hits = new[] { Hit("Dune", "Frank Herbert", 90000), Hit("Dune: House Atreides", "Brian Herbert", 300) };
            ScoreMatcher.Pick("Dune: House Atreides", "Brian Herbert", hits)!.Title.Should().Be("Dune: House Atreides");
        }

        [Fact]
        public void Pick_RefusesCollectionsAndMultiWorkTitles()
        {
            var lib = ("Project Hail Mary", "Andy Weir");
            ScoreMatcher.Pick(lib.Item1, lib.Item2, new[] { Hit("Project Hail Mary / Artemis / The Martian", "Andy Weir", 500) }).Should().BeNull();
            ScoreMatcher.Pick("The Eye of the World", "Robert Jordan", new[] { Hit("The Eye of the World Box Set", "Robert Jordan", 500) }).Should().BeNull();
            ScoreMatcher.Pick("The Eye of the World", "Robert Jordan", new[] { Hit("The Eye of the World Collection: Books 1-3", "Robert Jordan", 500) }).Should().BeNull();
            // …unless the library title IS the collection.
            ScoreMatcher.Pick("The Three-Body Problem Trilogy", "Cixin Liu", new[] { Hit("The Three-Body Problem Trilogy", "Cixin Liu", 105) }).Should().NotBeNull();
        }

        [Fact]
        public void Pick_NeedsAtLeastFiveRatings()
        {
            ScoreMatcher.Pick("Beloved", "Toni Morrison", new[] { Hit("Beloved", "Toni Morrison", 4.0, 4) }).Should().BeNull();
            ScoreMatcher.Pick("Beloved", "Toni Morrison", new[] { Hit("Beloved", "Toni Morrison", 4.0, 5) }).Should().NotBeNull();
            ScoreMatcher.MinCount.Should().Be(5);
        }

        [Fact]
        public void Pick_MatchesThroughAVolumeTail()
        {
            ScoreMatcher.Pick("Harry Potter and the Sorcerer's Stone, Book 1", "J.K. Rowling", new[] { Hit("Harry Potter and the Sorcerer's Stone", "J.K. Rowling") }).Should().NotBeNull();
            ScoreMatcher.Pick("Foundation: Foundation, Book 1", "Isaac Asimov", new[] { Hit("Foundation", "Isaac Asimov") }).Should().NotBeNull();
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

        /// <summary>The standard Audible shape "Title: Series, Book N" — the series page or a bundle equal to the TAIL must never win.</summary>
        [Fact]
        public void Pick_AudibleShape_TakesTheBookNotTheSeriesOrBundle()
        {
            var finalEmpire = new[] { Hit("Mistborn: The Final Empire", "Brandon Sanderson", 4.46, 6484), Hit("Mistborn", "Brandon Sanderson", 4.92, 12), Hit("The Final Empire (3 of 3)", "Brandon Sanderson", 4.46, 12) };
            ScoreMatcher.Pick("The Final Empire: Mistborn, Book 1", "Brandon Sanderson", finalEmpire)!.Title.Should().Be("Mistborn: The Final Empire", "swapped order beats the bundle");

            var stormlight = new[] { Hit("The Stormlight Archive", "Brandon Sanderson", 4.7, 900), Hit("Words of Radiance", "Brandon Sanderson", 4.76, 3000) };
            ScoreMatcher.Pick("Words of Radiance: The Stormlight Archive, Book 2", "Brandon Sanderson", stormlight)!.Title.Should().Be("Words of Radiance");
            ScoreMatcher.Pick("Words of Radiance: The Stormlight Archive, Book 2", "Brandon Sanderson", stormlight.Take(1)).Should().BeNull("the series page is not the book");

            var expanse = new[] { Hit("The Expanse", "James S. A. Corey", 4.5, 500), Hit("Leviathan Wakes", "James S. A. Corey", 4.2, 2000) };
            ScoreMatcher.Pick("Leviathan Wakes: The Expanse, Book 1", "James S. A. Corey", expanse)!.Title.Should().Be("Leviathan Wakes");
        }

        /// <summary>"Series: Book" where the book happens to start with A/An or contain "Book" — the head is still the series.</summary>
        [Fact]
        public void Pick_SeriesColonBook_NeverTakesTheSeriesPage()
        {
            ScoreMatcher.Pick("A Song of Ice and Fire: A Game of Thrones", "George R. R. Martin", new[] { Hit("A Song of Ice and Fire", "George R. R. Martin", 4.6, 800) }).Should().BeNull();
            ScoreMatcher.Pick("A Song of Ice and Fire: A Game of Thrones", "George R. R. Martin", new[] { Hit("A Game of Thrones", "George R. R. Martin", 4.4, 9000) })!.Title.Should().Be("A Game of Thrones");
            ScoreMatcher.Pick("Discworld: A Hat Full of Sky", "Terry Pratchett", new[] { Hit("Discworld", "Terry Pratchett", 4.5, 300) }).Should().BeNull();
            ScoreMatcher.Pick("His Dark Materials: The Book of Dust", "Philip Pullman", new[] { Hit("His Dark Materials", "Philip Pullman", 4.3, 700) }).Should().BeNull();
        }

        [Theory]
        [InlineData("The Final Empire (3 of 3)", "The Final Empire: Mistborn, Book 1", true)]
        [InlineData("The Final Empire ( 2 of 3 )", "The Final Empire", true)]
        [InlineData("Dune, Part 2", "Dune", true)]
        [InlineData("Dune, Disc 4", "Dune", true)]
        [InlineData("Dune, Vol. 2", "Dune", true)]
        [InlineData("Dune, Part 2", "Dune, Part 2", false)]
        [InlineData("Mistborn: The Final Empire", "The Final Empire: Mistborn, Book 1", false)]
        public void IsFragment_FlagsSplitEditions(string candidate, string library, bool expected)
        {
            ScoreMatcher.IsFragment(library, candidate).Should().Be(expected);
        }

        [Fact]
        public void Pick_TolkienSubtitle_TakesTheBookByItsHead()
        {
            var hits = new[] { Hit("The Lord of the Rings", "J.R.R. Tolkien", 4.5, 20000), Hit("The Two Towers", "J.R.R. Tolkien", 4.4, 8000) };

            ScoreMatcher.Pick("The Two Towers: Being the Second Part of The Lord of the Rings", "J.R.R. Tolkien", hits)!.Title.Should().Be("The Two Towers");
            ScoreMatcher.Pick("The Two Towers: Being the Second Part of The Lord of the Rings", "J.R.R. Tolkien", hits.Take(1)).Should().BeNull("the trilogy page is not the book");
        }
    }
}
