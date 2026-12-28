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
        public void Normalize_StripsNoiseAndArticles(string? title, string expected)
        {
            TitleNormalizer.Normalize(title).Should().Be(expected);
        }

        [Fact]
        public void Variants_AddTheTitleBeforeASubtitleAsASecondKey()
        {
            TitleNormalizer.Variants("A Drop of Corruption: An Ana and Din Mystery (Shadow of the Leviathan, Book 2)")
                .Should().Equal("drop of corruption an ana and din mystery", "drop of corruption");
            TitleNormalizer.Variants("Dune - The Graphic Novel").Should().Equal("dune the graphic novel", "dune");
        }

        [Fact]
        public void Variants_DoNotRepeatAnIdenticalHead()
        {
            TitleNormalizer.Variants("Beloved").Should().Equal("beloved");
            TitleNormalizer.Variants(": nothing").Should().Equal("nothing");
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
