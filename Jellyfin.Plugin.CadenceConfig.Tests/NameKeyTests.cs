using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Discover;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class NameKeyTests
    {
        [Theory]
        [InlineData("Beyoncé", "beyonce")]
        [InlineData("  The  Weeknd ", "the weeknd")]
        [InlineData("MØ", "mø")]
        [InlineData("Sigur Rós", "sigur ros")]
        [InlineData("AC/DC", "ac/dc")]
        [InlineData("", "")]
        [InlineData("   ", "")]
        [InlineData(null, "")]
        public void Of_FoldsCaseAccentsAndWhitespace_KeepsPunctuation(string? name, string expected)
        {
            NameKey.Of(name).Should().Be(expected);
        }

        [Theory]
        [InlineData("Beyoncé", "BEYONCE", true)]
        [InlineData("Daft Punk", "daft  punk", true)]
        [InlineData("Daft Punk", "Daft Punk feat. Pharrell", false)]
        [InlineData("", "", false)]
        [InlineData(null, "x", false)]
        public void Same_MatchesUnderTheKey_NeverOnBlank(string? left, string? right, bool expected)
        {
            NameKey.Same(left, right).Should().Be(expected);
        }
    }
}
