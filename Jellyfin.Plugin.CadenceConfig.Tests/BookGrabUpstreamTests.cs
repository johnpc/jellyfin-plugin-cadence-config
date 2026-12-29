using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.BooksDiscover;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class BookGrabUpstreamTests
    {
        [Theory]
        [InlineData("http://10.0.0.14:3333", true)]
        [InlineData("https://bookgrab.example.com/", true)]
        [InlineData("", false)]
        [InlineData("   ", false)]
        [InlineData(null, false)]
        [InlineData("not a url", false)]
        [InlineData("ftp://x", false)]
        [InlineData("file:///etc/passwd", false)]
        public void IsValidBaseUrl_AcceptsOnlyAbsoluteHttp(string? url, bool expected)
        {
            BookGrabUpstream.IsValidBaseUrl(url).Should().Be(expected);
        }

        [Fact]
        public void Urls_TolerateATrailingSlash_AndEscapeTheQuery()
        {
            BookGrabUpstream.StatusUrl("http://bg:3333/").AbsoluteUri.Should().Be("http://bg:3333/api/status");
            BookGrabUpstream.GrabUrl("http://bg:3333").AbsoluteUri.Should().Be("http://bg:3333/api/grab");
            BookGrabUpstream.SearchUrl("http://bg:3333/", "Project Hail Mary & Andy Weir").AbsoluteUri
                .Should().Be("http://bg:3333/api/search?q=Project%20Hail%20Mary%20%26%20Andy%20Weir&category=audiobook&lang=en&sort=seeds");
            BookGrabUpstream.StatusTimeout.TotalSeconds.Should().Be(5);
        }
    }
}
