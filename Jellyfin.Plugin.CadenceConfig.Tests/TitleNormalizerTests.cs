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
            TitleNormalizer.Keys("Dune - The Graphic Novel").Should().Be(new TitleKeys("dune the graphic novel", "dune", "graphic novel", TailDescribes: true));
            TitleNormalizer.Keys("The Wheel of Time: The Eye of the World").Should().Be(new TitleKeys("wheel of time the eye of the world", "wheel of time", "eye of the world", TailDescribes: false));
            TitleNormalizer.Keys("Dune: House Atreides").TailDescribes.Should().BeFalse();
            TitleNormalizer.Keys("All Quiet on the Western Front: A Novel").TailDescribes.Should().BeTrue();
        }

        [Fact]
        public void Keys_LeaveHeadAndTailEmptyWithoutASubtitle_OrWhenTheyRepeatTheWhole()
        {
            TitleNormalizer.Keys("Beloved").Should().Be(new TitleKeys("beloved", string.Empty, string.Empty));
            TitleNormalizer.Keys(": nothing").Should().Be(new TitleKeys("nothing", string.Empty, string.Empty));
            TitleNormalizer.Keys("Foundation: Foundation, Book 1").Should().Be(new TitleKeys("foundation foundation", "foundation", "foundation", TailDescribes: true));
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
