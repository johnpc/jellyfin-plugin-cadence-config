using System.Collections.Generic;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.BooksDiscover;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class EnglishShelfTests
    {
        private static CatalogBook With(string key, bool? audio, params string[] langs) =>
            new() { Key = key, Title = key, HasAudiobook = audio, Languages = langs };

        [Fact]
        public void KeepsEnglishAndUnknownWithAudio_DropsForeignOnlyAndAudioless_KeepsOrder()
        {
            var shelf = new List<CatalogBook>
            {
                With("hc:1", true, "fr"),
                With("hc:2", true),
                With("hc:3", true, "pt", "en"),
                With("hc:4", true, "EN"),
                With("hc:5", true, "da", "nl"),
                With("hc:6", null),
                With("hc:7", false, "en"),
            };

            EnglishShelf.Filter(shelf)!.Should().Equal(shelf[1], shelf[2], shelf[3]);
            EnglishShelf.Filter(null).Should().BeNull("a failed catalog read stays a failure");
        }
    }
}
