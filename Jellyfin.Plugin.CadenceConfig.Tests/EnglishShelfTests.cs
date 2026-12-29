using System.Collections.Generic;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.BooksDiscover;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class EnglishShelfTests
    {
        private static CatalogBook With(string key, params string[] langs) => new() { Key = key, Title = key, Languages = langs };

        [Fact]
        public void KeepsEnglishAndUnknown_DropsForeignOnly_KeepsOrder()
        {
            var shelf = new List<CatalogBook>
            {
                With("hc:1", "fr"),
                With("hc:2"),
                With("hc:3", "pt", "en"),
                With("hc:4", "EN"),
                With("hc:5", "da", "nl"),
            };

            EnglishShelf.Filter(shelf)!.Should().Equal(shelf[1], shelf[2], shelf[3]);
            EnglishShelf.Filter(null).Should().BeNull("a failed catalog read stays a failure");
        }
    }
}
