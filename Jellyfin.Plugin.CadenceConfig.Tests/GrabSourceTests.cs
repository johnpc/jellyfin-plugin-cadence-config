using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.BooksDiscover;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class GrabSourceTests
    {
        [Theory]
        [InlineData("usenet", "https://www.myanonamouse.net/tor/download.php/x", "usenet")]
        [InlineData("MAM", "https://prowlarr/1/download?link=x", "mam")]
        [InlineData(null, "https://www.myanonamouse.net/tor/download.php/x", "mam")]
        [InlineData("", "https://prowlarr/1/download?link=x", "usenet")]
        [InlineData("bogus", null, "usenet")]
        public void StatedSourceWins_ElseTheLinkDecides(string? stated, string? link, string expected) =>
            GrabSource.Normalize(stated, link).Should().Be(expected);
    }
}
