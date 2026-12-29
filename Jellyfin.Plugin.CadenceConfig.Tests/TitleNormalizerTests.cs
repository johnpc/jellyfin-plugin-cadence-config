using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Scores;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class TitleNormalizerTests
    {
        [Theory]
        [InlineData("Project Hail Mary", "project hail mary")]
        [InlineData("The Martian", "martian")]
        [InlineData("A Gentleman in Moscow", "gentleman in moscow")]
        [InlineData("Death's End", "deaths end")]
        [InlineData("Bookshops & Bonedust", "bookshops bonedust")]
        [InlineData("All Quiet on the Western Front (Unabridged)", "all quiet on the western front")]
        [InlineData("Dune [Audiobook]", "dune")]
        [InlineData("  Beloved  ", "beloved")]
        [InlineData("", "")]
        [InlineData(null, "")]
        [InlineData("The", "the")]
        [InlineData("Harry Potter and the Sorcerer's Stone, Book 1", "harry potter and the sorcerers stone")]
        [InlineData("Foundation, Vol. 1", "foundation")]
        public void Normalize_StripsNoiseAndArticles(string? title, string expected)
        {
            TitleNormalizer.Normalize(title).Should().Be(expected);
        }

        [Fact]
        public void Keys_SplitATitleAroundItsSubtitle()
        {
            TitleNormalizer.Keys("A Drop of Corruption: An Ana and Din Mystery (Shadow of the Leviathan, Book 2)")
                .Should().Be(new TitleKeys("drop of corruption an ana and din mystery", "drop of corruption", "ana and din mystery", TailDescribes: true));
            TitleNormalizer.Keys("Dune - The Graphic Novel").Should().Be(new TitleKeys("dune the graphic novel", "dune", "graphic novel", TailDescribes: false));
            TitleNormalizer.Keys("The Wheel of Time: The Eye of the World").Should().Be(new TitleKeys("wheel of time the eye of the world", "wheel of time", "eye of the world", TailDescribes: false));
            TitleNormalizer.Keys("Dune: House Atreides").TailDescribes.Should().BeFalse();
            TitleNormalizer.Keys("All Quiet on the Western Front: A Novel").TailDescribes.Should().BeTrue();
        }

        [Theory]
        [InlineData("The Final Empire: Mistborn, Book 1", true)]
        [InlineData("Words of Radiance: The Stormlight Archive, Book 2", true)]
        [InlineData("Oathbringer: Book Three of the Stormlight Archive", true)]
        [InlineData("Leviathan Wakes: The Expanse, Book 1", true)]
        [InlineData("Beloved: A Novel", true)]
        [InlineData("Dune: Deluxe Edition", true)]
        [InlineData("Dune: Unabridged", true)]
        [InlineData("The Two Towers: Being the Second Part of The Lord of the Rings", true)]
        [InlineData("The Fellowship of the Ring: The First Part of The Lord of the Rings", true)]
        [InlineData("A Song of Ice and Fire: A Game of Thrones", false)]
        [InlineData("Discworld: A Hat Full of Sky", false)]
        [InlineData("His Dark Materials: The Book of Dust", false)]
        [InlineData("The Wheel of Time: The Eye of the World", false)]
        [InlineData("Dune: House Atreides", false)]
        [InlineData("Letters from a Stoic: Penguin Classics", true)]
        [InlineData("Meditations - A New Translation", true)]
        [InlineData("The Stranger: International Edition", true)]
        [InlineData("Good Omens: A Full Cast Production (Unabridged)", true)]
        [InlineData("Exhalation: Stories", true)]
        [InlineData("The Man Who Mistook His Wife for a Hat: and Other Clinical Tales", true)]
        [InlineData("Atomic Habits: Tiny Changes, Remarkable Results", false)]
        public void Keys_TailDescribes_OnlyForBlurbsAndEditions(string title, bool describes)
        {
            TitleNormalizer.Keys(title).TailDescribes.Should().Be(describes);
        }

        [Theory]
        [InlineData("Mistborn: The Final Empire", "final empire")]
        [InlineData("Dune - The Graphic Novel", "graphic novel")]
        [InlineData("Beloved", "")]
        public void CandidateTail_IsTheHitsPartAfterItsSubtitle(string candidate, string expected)
        {
            TitleNormalizer.CandidateTail(candidate).Should().Be(expected);
        }

        [Fact]
        public void Keys_LeaveHeadAndTailEmptyWithoutASubtitle_OrWhenTheyRepeatTheWhole()
        {
            TitleNormalizer.Keys("Beloved").Should().Be(new TitleKeys("beloved", string.Empty, string.Empty));
            TitleNormalizer.Keys(": nothing").Should().Be(new TitleKeys("nothing", string.Empty, string.Empty));
            TitleNormalizer.Keys("Foundation: Foundation, Book 1").Should().Be(new TitleKeys("foundation foundation", "foundation", "foundation", TailDescribes: true));
        }

        [Theory]
        [InlineData("Harry Potter and the Sorcerer's Stone, Book 1", "Harry Potter and the Sorcerer's Stone")]
        [InlineData("A Drop of Corruption: An Ana and Din Mystery (Shadow of the Leviathan, Book 2)", "A Drop of Corruption")]
        [InlineData("Oathbringer: Book Three of the Stormlight Archive", "Oathbringer")]
        [InlineData("The Stranger: International Edition", "The Stranger")]
        [InlineData("The Wheel of Time: The Eye of the World", "The Wheel of Time: The Eye of the World")]
        [InlineData("01 Spin", "Spin")]
        [InlineData("Shōgun, Part One", "Shōgun")]
        [InlineData("The Unselected Journals of Emma M. Lion: Vol. 5 (Unabridged)", "The Unselected Journals of Emma M. Lion, Vol. 5")]
        [InlineData("The Unselected Journals of Emma M. Lion: Vol. 1: The Unselected Journals of Emma M. Lion, Book 1", "The Unselected Journals of Emma M. Lion")]
        [InlineData("  Beloved  ", "Beloved")]
        [InlineData("(Unabridged)", "(Unabridged)")]
        public void SearchTitle_DropsParentheticalsAndVolumeTails_ButNeverGoesEmpty(string title, string expected)
        {
            TitleNormalizer.SearchTitle(title).Should().Be(expected);
        }

        [Theory]
        [InlineData("Night Road - Kristin Hannah", "", "Night Road - Kristin Hannah")]
        [InlineData("Night Road - Kristin Hannah", "Kristin Hannah", "Night Road")]
        [InlineData("George Orwell’s 1984", "George Orwell, Joe White - adaptation", "1984")]
        [InlineData("Seneca's Letters from a Stoic", "Seneca", "Letters from a Stoic")]
        [InlineData("Toni Morrison's Beloved", "Someone Else", "Toni Morrison's Beloved")]
        [InlineData("01 We Are Legion (We Are Bob)", "Dennis E. Taylor (Bobiverse)", "We Are Legion (We Are Bob)")]
        public void LibraryTitle_StripsTheLibrarysOwnAuthorAndTrackNumbers(string title, string author, string expected)
        {
            TitleNormalizer.LibraryTitle(title, author).Should().Be(expected);
        }

        [Theory]
        [InlineData("Guns, Germs and Steel: The Fate of Human Societies (Unabridged)", "Guns, Germs and Steel")]
        [InlineData("Atomic Habits: Tiny Changes, Remarkable Results", "Atomic Habits")]
        [InlineData("Beloved", "")]
        public void HeadText_IsTheRawTitleBeforeItsSubtitle(string title, string expected)
        {
            TitleNormalizer.HeadText(title).Should().Be(expected);
        }

        [Theory]
        [InlineData("The Unselected Journals of Emma M. Lion, Vol. 3", 3)]
        [InlineData("The Unselected Journals of Emma M. Lion: Vol. 1: The Unselected Journals of Emma M. Lion, Book 1", 1)]
        [InlineData("Shōgun, Part One", 1)]
        [InlineData("In Space, No One Can Hear You Scream", null)]
        [InlineData("Dune, No. 3", 3)]
        [InlineData("Capital: A Critique of Political Economy, Volume 2", 2)]
        [InlineData("Oathbringer: Book Three of the Stormlight Archive", 3)]
        [InlineData("Beloved", null)]
        public void VolumeNumbers_ReadDigitsAndWords(string title, int? expected)
        {
            VolumeNumbers.Of(title).Should().Be(expected);
        }

        [Theory]
        [InlineData("guns germs and steel the fate of human societies", "guns germs and steel the fates of human societies")]
        [InlineData("4 hour workweek escape 9 5 live anywhere and join the new rich", "4 hour work week escape the 9 5 live anywhere join the new rich")]
        public void Loose_EqualisesPluralsCompoundsAndArticles(string a, string b)
        {
            LooseTitle.Of(a).Should().Be(LooseTitle.Of(b));
        }

        [Fact]
        public void Loose_KeepsDifferentTitlesApart()
        {
            LooseTitle.Of("stranger").Should().NotBe(LooseTitle.Of("strangers in paradise"));
            LooseTitle.Of("dune").Should().NotBe(LooseTitle.Of("dune messiah"));
            LooseTitle.Of("glass").Should().Be("glass", "a double-s word is not a plural");
        }

        [Fact]
        public void Keys_FlagATitleEndingInABangOrQuestion()
        {
            TitleNormalizer.Keys("You're It!").Exclaims.Should().BeTrue();
            TitleNormalizer.Keys("Do Androids Dream of Electric Sheep?").Exclaims.Should().BeTrue();
            TitleNormalizer.Keys("You're It! (Unabridged)").Exclaims.Should().BeTrue();
            TitleNormalizer.Keys("Beloved").Exclaims.Should().BeFalse();
        }

        [Fact]
        public void Normalize_FoldsAccentsAndTrackNumbers()
        {
            TitleNormalizer.Normalize("Shōgun").Should().Be("shogun");
            TitleNormalizer.Normalize("01 Spin").Should().Be("spin");
            TitleNormalizer.Normalize("1984").Should().Be("1984");
            TitleNormalizer.Normalize("Shōgun, Part One").Should().Be("shogun");
            TitleNormalizer.Normalize("In Space, No One Can Hear You Scream").Should().Be("in space no one can hear you scream");
        }

        [Fact]
        public void LibraryAuthors_DropRolesAndNotes()
        {
            LibraryAuthors.Names("Neil Strauss - contributor, Kevin Hart").Should().Equal("Kevin Hart");
            LibraryAuthors.Names("Karl Marx, Paul North - editor, Paul Reitter - translator").Should().Equal("Karl Marx");
            LibraryAuthors.Names("Gregory Hays - translator").Should().BeEmpty("a translator alone is not the author; the match then needs the whole title");
            LibraryAuthors.Surnames("Marcus Aurelius, Gregory Hays/Roger Davis (Narrator)").Should().Equal(new[] { "aurelius", "hays" }, "a narrator is not an author");
            LibraryAuthors.Names("Neil Gaiman, Ray Porter - narrator, Jane Doe (Read by)").Should().Equal("Neil Gaiman");
            LibraryAuthors.Surnames("Philip K. Dick (Blade Runner)").Should().Equal("dick");
            LibraryAuthors.Surnames("Karl Marx, Paul North - editor, Paul Reitter - translator").Should().Equal("marx");
            LibraryAuthors.Names(null).Should().BeEmpty();
        }

        [Theory]
        [InlineData("All Quiet on the Western Front: A Novel", "all quiet on the western front")]
        [InlineData("The Fellowship of the Ring, Being the First Part of The Lord of the Rings", "fellowship of the ring")]
        [InlineData("The Eye of the World (The Wheel of Time, Book 1)", "eye of the world")]
        [InlineData("Dune - The Graphic Novel", "dune")]
        [InlineData("Harry Potter and the Philosopher's Stone", "")]
        [InlineData(": odd", "")]
        public void CandidateHead_IsTheHitsOwnTitleBeforeItsSubtitle(string candidate, string expected)
        {
            TitleNormalizer.CandidateHead(candidate).Should().Be(expected);
        }

        [Theory]
        [InlineData("Erich Maria Remarque", "remarque")]
        [InlineData("Ezra Klein, Derek Thompson", "klein")]
        [InlineData("Sarah J. Maas", "maas")]
        [InlineData("", "")]
        [InlineData(null, "")]
        public void Surname_IsTheLastWordOfTheFirstAuthor(string? author, string expected)
        {
            LibraryAuthors.Surname(author).Should().Be(expected);
        }
    }
}
