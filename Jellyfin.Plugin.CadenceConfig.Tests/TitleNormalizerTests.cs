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
        [InlineData("A Drop of Corruption: An Ana and Din Mystery (Shadow of the Leviathan, Book 2)", "A Drop of Corruption: An Ana and Din Mystery")]
        [InlineData("Oathbringer: Book Three of the Stormlight Archive", "Oathbringer: Book Three of the Stormlight Archive")]
        [InlineData("  Beloved  ", "Beloved")]
        [InlineData("(Unabridged)", "(Unabridged)")]
        public void SearchTitle_DropsParentheticalsAndVolumeTails_ButNeverGoesEmpty(string title, string expected)
        {
            TitleNormalizer.SearchTitle(title).Should().Be(expected);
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
            TitleNormalizer.Surname(author).Should().Be(expected);
        }
    }
}
