using System;
using System.Collections.Generic;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.BooksDiscover;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class SearchEnrichmentTests
    {
        private static CatalogBook Book(string key, int? audio = null, bool? hasAudio = null, string? description = null, params string[] genres) =>
            new()
            {
                Source = BookSource.Hardcover,
                Key = key,
                Title = key,
                AudioSeconds = audio,
                HasAudiobook = hasAudio,
                Description = description,
                Genres = genres,
            };

        [Fact]
        public void FillsRunningTimeAndGaps_KeepsHitOrderAndHitValues()
        {
            var hits = new List<CatalogBook> { Book("hc:2", hasAudio: true, description: "from search"), Book("hc:1") };
            var full = new List<CatalogBook> { Book("hc:1", 3600, false, "full one", "Fantasy"), Book("hc:2", 7200, false, "full two", "Horror") };

            var result = SearchEnrichment.Apply(hits, full);

            result.Should().HaveCount(2);
            result[0].Key.Should().Be("hc:2", "hit order wins");
            result[0].AudioSeconds.Should().Be(7200);
            result[0].HasAudiobook.Should().BeTrue("the hit's own value wins");
            result[0].Description.Should().Be("from search");
            result[0].Genres.Should().ContainSingle().Which.Should().Be("Horror", "an empty hit list is filled");
            result[1].AudioSeconds.Should().Be(3600);
            result[1].HasAudiobook.Should().BeFalse();
            result[1].Description.Should().Be("full one");
        }

        [Fact]
        public void HitsWithoutARecord_AreLeftAlone()
        {
            var hits = new List<CatalogBook> { Book("hc:9") };

            var result = SearchEnrichment.Apply(hits, Array.Empty<CatalogBook>());

            result.Should().ContainSingle().Which.AudioSeconds.Should().BeNull();
        }

        [Fact]
        public void HardcoverId_ReadsOnlyNumericHardcoverKeys()
        {
            CatalogKey.HardcoverId("hc:446681").Should().Be(446681);
            CatalogKey.HardcoverId("ol:OL27448W").Should().BeNull();
            CatalogKey.HardcoverId("hc:abc").Should().BeNull();
            CatalogKey.HardcoverId(null).Should().BeNull();
        }
    }
}
