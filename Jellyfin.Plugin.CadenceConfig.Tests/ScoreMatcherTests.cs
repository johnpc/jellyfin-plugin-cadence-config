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
        public void Pick_SameWorkInTwoEditions_TakesTheMostRated_EvenOverTheExactTitle()
        {
            var hits = new[] { Hit("The Martian: Classroom Edition", "Andy Weir", 4.0, 99999), Hit("The Martian", "Andy Weir", 4.4, 10) };

            ScoreMatcher.Pick("The Martian", "Andy Weir", hits)!.Title.Should().Be("The Martian: Classroom Edition", "same work, most readers");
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

            ScoreMatcher.Pick("Abundance", "Ezra Klein, Derek Thompson", hits).Should().NotBeNull("any library author may agree — Jellyfin lists co-authors, narrators and contributors in one field");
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
            ScoreMatcher.TitleScore(TitleNormalizer.Keys("Beloved"), new ScoreCandidate("   ", System.Array.Empty<string>(), null, 0, string.Empty)).Should().Be(0);
            ScoreMatcher.TitleScore(TitleNormalizer.Keys(" "), new ScoreCandidate("Beloved", System.Array.Empty<string>(), null, 0, string.Empty)).Should().Be(0);
        }

        [Fact]
        public void TitleScore_RanksWholeTitleOverTailOverHeadOverPrefix()
        {
            var keys = TitleNormalizer.Keys("The Wheel of Time: The Eye of the World");
            ScoreMatcher.TitleScore(keys, new ScoreCandidate("The Wheel of Time: The Eye of the World", System.Array.Empty<string>(), null, 0, string.Empty)).Should().Be(1.0);
            ScoreMatcher.TitleScore(keys, new ScoreCandidate("The Eye of the World (The Wheel of Time, Book 1)", System.Array.Empty<string>(), null, 0, string.Empty)).Should().Be(0.9);
            ScoreMatcher.TitleScore(keys, new ScoreCandidate("The Wheel of Time", System.Array.Empty<string>(), null, 0, string.Empty)).Should().Be(0, "the tail is a book, so the head is the series — never a stand-in");
            ScoreMatcher.TitleScore(keys, new ScoreCandidate("The Wheel of Time: The Eye of the World: Deluxe Edition", System.Array.Empty<string>(), null, 0, string.Empty)).Should().Be(0, "a hit's head is its part before the FIRST separator; two-level titles stay conservative");
            ScoreMatcher.TitleScore(TitleNormalizer.Keys("All Quiet on the Western Front"), new ScoreCandidate("All Quiet on the Western Front: A Novel", System.Array.Empty<string>(), null, 0, string.Empty)).Should().Be(0.8);
            ScoreMatcher.TitleScore(TitleNormalizer.Keys("The Fellowship of the Ring"), new ScoreCandidate("The Fellowship of the Ring, Being the First Part of The Lord of the Rings", System.Array.Empty<string>(), null, 0, string.Empty)).Should().Be(0.8);
            ScoreMatcher.TitleScore(TitleNormalizer.Keys("A Drop of Corruption: An Ana and Din Mystery"), new ScoreCandidate("A Drop of Corruption", System.Array.Empty<string>(), null, 0, string.Empty)).Should().Be(0.85);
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
        public void Pick_NeedsAtLeastOneRating_ButNoMore()
        {
            ScoreMatcher.Pick("Beloved", "Toni Morrison", new[] { Hit("Beloved", "Toni Morrison", 4.0, 0) }).Should().BeNull("no ratings, no score");
            ScoreMatcher.Pick("Beloved", "Toni Morrison", new[] { Hit("Beloved", "Toni Morrison", 4.0, 1) }).Should().NotBeNull("one reader is thin but the owner wants it shown");
            ScoreMatcher.MinCount.Should().Be(1);
        }

        [Fact]
        public void Pick_LooseWholeTitle_SurvivesPluralsCompoundsAndArticles()
        {
            var guns = new ScoreCandidate("Guns, Germs, and Steel: The Fates of Human Societies", new[] { "Jared Diamond" }, 3.91, 1136, "u/guns", "Civilizations Rise and Fall", null, false, true);
            ScoreMatcher.Pick("Guns, Germs and Steel: The Fate of Human Societies (Unabridged)", "Jared Diamond", new[] { guns })!.Url.Should().Be("u/guns");

            var workWeek = Standalone("The 4-Hour Work Week: Escape the 9-5, Live Anywhere and Join the New Rich", "Timothy Ferriss", 3.59, 681);
            ScoreMatcher.Pick("The 4-Hour Workweek: Escape 9-5, Live Anywhere, and Join the New Rich (Expanded and Updated)", "Timothy Ferriss", new[] { workWeek })!.Url.Should().Be(workWeek.Url);

            // Loose is for the WHOLE title only: "The Stranger" is not "Strangers" by someone else, and never a different Camus work.
            ScoreMatcher.Pick("The Stranger", "Albert Camus", new[] { Hit("Strangers", "Someone Else", 4.0, 50) }).Should().BeNull();
        }

        [Fact]
        public void Pick_ATitleEndingInABang_IsACompleteHead()
        {
            var hit = Hit("You're It! On Hiding, Seeking, and Being Found", "Alan Watts", 4.56, 9);
            ScoreMatcher.Pick("You're It!", "Alan Watts", new[] { hit })!.Url.Should().Be(hit.Url);
            ScoreMatcher.Pick("You're It!", "Alan Watts", new[] { Hit("You're It: Crisis, Change, and How to Lead", "Leonard J. Marcus", 4.0, 3) }).Should().BeNull("another author");
            ScoreMatcher.Pick("You're It", "Alan Watts", new[] { Hit("You're It Now", "Alan Watts", 4.0, 3) }).Should().BeNull("without the bang a continuation is another work");
        }

        [Fact]
        public void Pick_LooserRules_NeedTheHitsPrimaryAuthorToBeOurs()
        {
            // A novelisation listing the source author second is not the novel.
            var knockOff = new ScoreCandidate("Blade Runner: A Story of the Future", new[] { "Les Martin", "Philip K. Dick", "Hampton Fancher" }, 2.0, 4, "u/knockoff");
            ScoreMatcher.Pick("Blade Runner", "Philip K. Dick (Blade Runner)", new[] { knockOff }).Should().BeNull();
            // …but a whole-title match may list our author anywhere (translators and co-authors come first on some records).
            ScoreMatcher.Pick("Death's End", "Cixin Liu", new[] { new ScoreCandidate("Death's End", new[] { "Ken Liu", "Cixin Liu" }, 4.3, 1953, "u/de") }).Should().NotBeNull();
            // Co-author listed first still counts for a longer hit.
            ScoreMatcher.Pick("I Can't Make This Up", "Neil Strauss - contributor, Kevin Hart", new[] { Hit("I Can't Make This Up: Life Lessons", "Kevin Hart", 4.11, 74) }).Should().NotBeNull();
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
            var surnames = surname.Length == 0 ? System.Array.Empty<string>() : new[] { surname };
            HitFilters.IsDerivative(libraryKey, surnames, new ScoreCandidate(candidate, System.Array.Empty<string>(), null, 0, string.Empty)).Should().Be(expected);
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
        [InlineData("The Unselected Journals of Emma M. Lion, Vol. 3", "The Unselected Journals of Emma M. Lion: Vol. 3 (Unabridged)", false)]
        [InlineData("Capital: A Critique of Political Economy, Volume 1", "Capital (Unabridged)", true)]
        [InlineData("Mistborn: The Final Empire", "The Final Empire: Mistborn, Book 1", false)]
        public void IsFragment_FlagsSplitEditions(string candidate, string library, bool expected)
        {
            HitFilters.IsFragment(library, candidate).Should().Be(expected);
        }

        [Fact]
        public void Pick_TolkienSubtitle_TakesTheBookByItsHead()
        {
            var hits = new[] { Hit("The Lord of the Rings", "J.R.R. Tolkien", 4.5, 20000), Hit("The Two Towers", "J.R.R. Tolkien", 4.4, 8000) };

            ScoreMatcher.Pick("The Two Towers: Being the Second Part of The Lord of the Rings", "J.R.R. Tolkien", hits)!.Title.Should().Be("The Two Towers");
            ScoreMatcher.Pick("The Two Towers: Being the Second Part of The Lord of the Rings", "J.R.R. Tolkien", hits.Take(1)).Should().BeNull("the trilogy page is not the book");
        }

        private static ScoreCandidate Standalone(string title, string author, double rating = 4.2, int count = 100) =>
            new(title, new[] { author }, rating, count, "https://x/" + title, null, null, IsCompilation: false, HasSeriesInfo: true);

        /// <summary>Nonfiction "Title: Subtitle" where the catalogue's title is the bare head or carries its own subtitle.</summary>
        [Fact]
        public void Pick_SharedHead_OnlyWhenTheCatalogueKnowsTheHitIsStandalone()
        {
            var atomic = ScoreMatcher.Pick("Atomic Habits: Tiny Changes, Remarkable Results", "James Clear", new[] { Standalone("Atomic habits: An Easy & Proven Way to Build Good Habits & Break Bad Ones", "James Clear", 4.18, 2986) });
            atomic!.Count.Should().Be(2986);
            ScoreMatcher.Pick("David and Goliath: Underdogs, Misfits, and the Art of Battling Giants", "Malcolm Gladwell", new[] { Standalone("David and Goliath", "Malcolm Gladwell", 3.77, 343) }).Should().NotBeNull();

            // The same shape from Open Library (no series info) stays null: it could be a series page.
            ScoreMatcher.Pick("Atomic Habits: Tiny Changes, Remarkable Results", "James Clear", new[] { Hit("Atomic Habits", "James Clear") }).Should().BeNull();
            // And a hit that is in a series, or a compilation, never takes a sibling by its shared head.
            var wotSibling = new ScoreCandidate("The Wheel of Time: The Great Hunt", new[] { "Robert Jordan" }, 4.2, 900, "u", "The Wheel of Time", 2, false, true);
            ScoreMatcher.Pick("The Wheel of Time: The Eye of the World", "Robert Jordan", new[] { wotSibling }).Should().BeNull();
            var wotBox = new ScoreCandidate("The Wheel of Time", new[] { "Robert Jordan" }, 4.6, 300, "u", null, null, IsCompilation: true, HasSeriesInfo: true);
            ScoreMatcher.Pick("The Wheel of Time: The Eye of the World", "Robert Jordan", new[] { wotBox }).Should().BeNull();
        }

        [Fact]
        public void Pick_EditionTails_LetTheHeadMatch()
        {
            ScoreMatcher.Pick("Letters from a Stoic: Penguin Classics", "Seneca", new[] { Hit("Letters from a Stoic", "Seneca", 4.16, 179) }).Should().NotBeNull();
            ScoreMatcher.Pick("Meditations - A New Translation", "Marcus Aurelius, Gregory Hays/Roger Davis (Narrator)", new[] { Hit("Meditations", "Marcus Aurelius", 4.17, 1100) }).Should().NotBeNull();
            ScoreMatcher.Pick("Exhalation: Stories", "Ted Chiang", new[] { Hit("Exhalation", "Ted Chiang", 4.3, 1143) }).Should().NotBeNull();
            ScoreMatcher.Pick("Good Omens: A Full Cast Production (Unabridged)", "Neil Gaiman, Terry Pratchett", new[] { Standalone("Good Omens: The Nice and Accurate Prophecies of Agnes Nutter, Witch", "Neil Gaiman", 4.16, 2656) }).Should().NotBeNull();
        }

        [Fact]
        public void Pick_AuthorNoiseInTheLibraryTitle()
        {
            // "Title - Author" with an EMPTY author field: the tail is the hit's author, so the head is the title.
            ScoreMatcher.Pick("Night Road - Kristin Hannah", string.Empty, new[] { Hit("Night Road", "Kristin Hannah", 4.05, 107) }).Should().NotBeNull();
            ScoreMatcher.Pick("Night Road - Kristin Hannah", string.Empty, new[] { Hit("Night Road", "Someone Else", 4.05, 107) }).Should().BeNull();
            // "Author's Title" when the author IS the library's author; a stranger's possessive stays commentary.
            ScoreMatcher.Pick("George Orwell’s 1984", "George Orwell, Joe White - adaptation", new[] { Hit("1984", "George Orwell", 4.3, 5000) }).Should().NotBeNull();
            ScoreMatcher.Pick("Toni Morrison's Beloved", "Harold Bloom", new[] { Hit("Beloved", "Toni Morrison", 3.9, 667) }).Should().BeNull();
            // A leading track number.
            ScoreMatcher.Pick("01 Spin", "Robert Charles Wilson (Spin)", new[] { Hit("Spin", "Robert Charles Wilson", 4.0, 600) }).Should().NotBeNull();
        }

        [Fact]
        public void Pick_AuthorNamedHead_IsACompilation()
        {
            ScoreMatcher.Pick("Albert Camus: The Plague, The Outsider & More", "Albert Camus", new[] { Hit("The Plague", "Albert Camus", 3.96, 758), Standalone("Albert Camus", "Albert Camus", 4.0, 50) }).Should().BeNull();
        }

        [Fact]
        public void Pick_VolumeNumbersMustAgree()
        {
            var vol1 = Hit("The Unselected Journals of Emma M. Lion, Vol. 1", "Beth Brower", 3.94, 186);
            var vol3 = Hit("The Unselected Journals of Emma M. Lion, Vol. 3", "Beth Brower", 4.31, 93);
            ScoreMatcher.Pick("The Unselected Journals of Emma M. Lion: Vol. 3 (Unabridged)", "Beth Brower", new[] { vol1, vol3 })!.Count.Should().Be(93);
            ScoreMatcher.Pick("The Unselected Journals of Emma M. Lion: Vol. 3 (Unabridged)", "Beth Brower", new[] { vol1 }).Should().BeNull();
            ScoreMatcher.Pick("The Unselected Journals of Emma M. Lion: Vol. 1: The Unselected Journals of Emma M. Lion, Book 1", "Beth Brower", new[] { vol1, vol3 })!.Count.Should().Be(186);
            ScoreMatcher.Pick("Shōgun, Part One", "James Clavell", new[] { Hit("Shogun", "James Clavell", 4.4, 2000) }).Should().NotBeNull("the part number only has to agree when both sides state one");
        }

        [Fact]
        public void Pick_RefusesAFlaggedCompilation_EvenWithAnExactTitle()
        {
            var flagged = new ScoreCandidate("Mistborn", new[] { "Brandon Sanderson" }, 4.9, 12, "u", null, null, IsCompilation: true, HasSeriesInfo: true);
            ScoreMatcher.Pick("Mistborn", "Brandon Sanderson", new[] { flagged }).Should().BeNull();
        }

        /// <summary>A blurb tail on the library side must not open the shared-head door to series siblings.</summary>
        [Fact]
        public void Pick_SharedHead_NeverTakesASeriesSibling_EvenWhenTheLibraryTailIsABlurb()
        {
            var secret = new ScoreCandidate("Mistborn: Secret History", new[] { "Brandon Sanderson" }, 4.3, 9000, "u/secret", "The Mistborn Saga", 3.5, false, true);
            var final = new ScoreCandidate("Mistborn: The Final Empire", new[] { "Brandon Sanderson" }, 4.46, 5000, "u/final", "The Mistborn Saga", 1, false, true);

            ScoreMatcher.Pick("Mistborn: Anniversary Edition", "Brandon Sanderson", new[] { secret, final }).Should().BeNull();
            // A standalone work with the same head still matches (the nonfiction "Title: Subtitle" shape).
            ScoreMatcher.Pick("Mistborn: Anniversary Edition", "Brandon Sanderson", new[] { Standalone("Mistborn: A Novel", "Brandon Sanderson", 4.4, 300) }).Should().NotBeNull();
        }

        [Fact]
        public void Pick_NarratorsAreNotAuthors()
        {
            var davis = Hit("Meditations", "Roger Davis", 4.1, 40);
            ScoreMatcher.Pick("Meditations - A New Translation", "Marcus Aurelius, Gregory Hays/Roger Davis (Narrator)", new[] { davis }).Should().BeNull();
            ScoreMatcher.Pick("Meditations - A New Translation", "Marcus Aurelius, Ray Porter - narrator", new[] { Hit("Meditations", "Ray Porter", 4.1, 40) }).Should().BeNull();
            ScoreMatcher.Pick("Meditations - A New Translation", "Marcus Aurelius, Ray Porter - narrator", new[] { Hit("Meditations", "Marcus Aurelius", 4.17, 1100) }).Should().NotBeNull();
        }

        /// <summary>Hardcover often holds the same work twice, with and without its subtitle; the score John sees should come from
        /// the record most readers rated, not from whichever title happens to be the exact one.</summary>
        [Fact]
        public void Pick_SameWorkTwice_TakesTheRecordWithMostRatings()
        {
            var bare = Hit("I Can't Make This Up", "Kevin Hart", 4.67, 3);
            var subtitled = Hit("I Can't Make This Up: Life Lessons", "Kevin Hart", 4.11, 74);
            ScoreMatcher.Pick("I Can't Make This Up", "Kevin Hart", new[] { bare, subtitled })!.Count.Should().Be(74);
            ScoreMatcher.Pick("I Can't Make This Up", "Kevin Hart", new[] { subtitled, bare })!.Count.Should().Be(74, "order on the page does not matter");

            var longExact = Standalone("The Fourth Turning Is Here: What the Seasons of History Tell Us about How and When This Crisis Will End", "Neil Howe", 4.33, 3);
            var shortHead = Standalone("The Fourth Turning Is Here", "Neil Howe", 3.90, 10);
            ScoreMatcher.Pick("The Fourth Turning Is Here: What the Seasons of History Tell Us About How and When This Crisis Will End", "Neil Howe", new[] { longExact, shortHead })!.Count.Should().Be(10);

            // Exactness still decides between DIFFERENT works: "Dune" never takes "Dune: House Atreides" however many ratings it has.
            var dune = Hit("Dune", "Frank Herbert", 4.3, 9000);
            var atreides = Hit("Dune: House Atreides", "Brian Herbert", 3.9, 90000);
            ScoreMatcher.Pick("Dune", "Frank Herbert", new[] { dune, atreides })!.Title.Should().Be("Dune");
            ScoreMatcher.Pick("Dune", "Frank Herbert", new[] { atreides, dune })!.Title.Should().Be("Dune");
            // Known limit, by design: a same-author title that is the library title plus a subtitle counts as the same work
            // ("Beloved: A Novel"); a sequel titled that way ("Beloved: The Return") would be read the same. Catalogues title
            // sequels on their own, so the shape is rare; the alternative — always preferring the exact title — showed the
            // 3-reader record over the 74-reader one on the real library.
        }

        [Fact]
        public void SameWork_IsTitleOrHeadEquality()
        {
            var a = Hit("Beloved", "Toni Morrison");
            ScoreMatcher.SameWork(a, Hit("Beloved: A Novel", "Toni Morrison")).Should().BeTrue();
            ScoreMatcher.SameWork(Hit("Beloved: A Novel", "Toni Morrison"), a).Should().BeTrue();
            ScoreMatcher.SameWork(a, Hit("beloved", "X")).Should().BeTrue();
            ScoreMatcher.SameWork(a, Hit("Beloved Stranger", "X")).Should().BeFalse();
        }

        /// <summary>With one rating enough, a study guide wearing the exact title and listing the real author second must not slip in.</summary>
        [Fact]
        public void Pick_AThinExactTitleNeedsOurAuthorFirst()
        {
            var guide = new ScoreCandidate("Fahrenheit 451", new[] { "SparkNotes", "Ray Bradbury" }, 4.0, 1, "u/guide");
            ScoreMatcher.Pick("Fahrenheit 451", "Ray Bradbury", new[] { guide }).Should().BeNull("one reader and our author listed second");
            // The same record with many readers and the same author order would be a real edition.
            ScoreMatcher.Pick("Fahrenheit 451", "Ray Bradbury", new[] { guide with { Count = 2000 } }).Should().NotBeNull();
            // A thin record that lists our author first is fine.
            ScoreMatcher.Pick("Fahrenheit 451", "Ray Bradbury", new[] { new ScoreCandidate("Fahrenheit 451", new[] { "Ray Bradbury" }, 4.0, 1, "u/real") }).Should().NotBeNull();
            ScoreMatcher.ThinCount.Should().Be(10);
        }

        [Theory]
        [InlineData("Fahrenheit 451 (Spark Notes Literature Guide)")]
        [InlineData("Fahrenheit 451: Literature Guide")]
        [InlineData("Fahrenheit 451 Trivia")]
        [InlineData("Fahrenheit 451 (Illustrated Classics)")]
        public void Pick_RefusesStudyGuidesAndTrivia(string title)
        {
            ScoreMatcher.Pick("Fahrenheit 451", "Ray Bradbury", new[] { Hit(title, "Ray Bradbury", 4.0, 500) }).Should().BeNull();
        }

        /// <summary>Numbered series entries whose titles nest are two books, not one work in two editions.</summary>
        [Fact]
        public void Pick_SameWork_RespectsSeriesPositions()
        {
            var parent = new ScoreCandidate("Fablehaven", new[] { "Brandon Mull" }, 4.1, 2000, "u/fablehaven", "Fablehaven", 1, false, true);
            var sequel = new ScoreCandidate("Fablehaven: Rise of the Evening Star", new[] { "Brandon Mull" }, 4.2, 5000, "u/sequel", "Fablehaven", 2, false, true);
            ScoreMatcher.Pick("Fablehaven", "Brandon Mull", new[] { parent, sequel })!.Url.Should().Be("u/fablehaven");
            ScoreMatcher.Pick("Fablehaven", "Brandon Mull", new[] { sequel, parent })!.Url.Should().Be("u/fablehaven");
            ScoreMatcher.SameWork(parent, sequel).Should().BeFalse();

            var twilight = new ScoreCandidate("Twilight", new[] { "Stephenie Meyer" }, 3.6, 9000, "u/twilight", "The Twilight Saga", 1, false, true);
            var newMoon = new ScoreCandidate("Twilight: New Moon", new[] { "Stephenie Meyer" }, 3.5, 12000, "u/newmoon", "The Twilight Saga", 2, false, true);
            ScoreMatcher.Pick("Twilight", "Stephenie Meyer", new[] { newMoon, twilight })!.Url.Should().Be("u/twilight");

            // Two editions of the SAME numbered entry still merge to the most-rated record.
            var edition = new ScoreCandidate("Twilight: Collector's Edition", new[] { "Stephenie Meyer" }, 3.6, 30000, "u/edition", "The Twilight Saga", 1, false, true);
            ScoreMatcher.Pick("Twilight", "Stephenie Meyer", new[] { twilight, edition })!.Url.Should().Be("u/edition");
        }

        [Fact]
        public void Pick_BangHead_AndSameWork_Agree()
        {
            var exact = Hit("You're It!", "Alan Watts", 5.0, 1);
            var subtitled = Hit("You're It! On Hiding, Seeking, and Being Found", "Alan Watts", 4.56, 9);
            ScoreMatcher.Pick("You're It!", "Alan Watts", new[] { exact, subtitled })!.Count.Should().Be(9);
            TitleNormalizer.CandidateHead("You're It! On Hiding, Seeking, and Being Found").Should().Be("youre it");
            TitleNormalizer.CandidateHead("Do Androids Dream of Electric Sheep? and Other Stories").Should().Be("do androids dream of electric sheep");
        }
    }
}
