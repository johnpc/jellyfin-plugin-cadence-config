using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.BooksDiscover;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class CatalogKeyTests
    {
        [Fact]
        public void Of_PrefixesBySource()
        {
            CatalogKey.Of(BookSource.Hardcover, "123").Should().Be("hc:123");
            CatalogKey.Of(BookSource.OpenLibrary, "OL27448W").Should().Be("ol:OL27448W");
        }

        [Theory]
        [InlineData("hc:123", BookSource.Hardcover, "123")]
        [InlineData("ol:OL27448W", BookSource.OpenLibrary, "OL27448W")]
        public void Split_ReadsTheSourceAndId(string key, BookSource source, string id)
        {
            CatalogKey.Split(key).Should().Be((source, id));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("hc:")]
        [InlineData("ol:")]
        [InlineData("OL27448W")]
        [InlineData("HC:1")]
        public void Split_RefusesUnknownOrEmptyKeys(string? key)
        {
            CatalogKey.Split(key).Should().BeNull();
        }
    }
}
