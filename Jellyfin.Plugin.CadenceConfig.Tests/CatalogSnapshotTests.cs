using System;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Discover;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class CatalogSnapshotTests
    {
        private static readonly CatalogSnapshot Catalog = new(
            new[]
            {
                new CatalogArtist("a1", "Beyoncé"),
                new CatalogArtist("a2", "Daft Punk"),
                new CatalogArtist("a2-dup", "daft punk"),
                new CatalogArtist("a3", null),
            },
            new[]
            {
                new CatalogAlbum("b1", "Discovery", new[] { "Daft Punk" }),
                new CatalogAlbum("b2", "Greatest Hits", new[] { "Queen" }),
                new CatalogAlbum("b3", "Greatest Hits", new[] { "Various Artists", "ABBA" }),
                new CatalogAlbum("b4", "", new[] { "Nobody" }),
            });

        [Theory]
        [InlineData("beyonce", "a1")]
        [InlineData("DAFT PUNK", "a2")]
        [InlineData("Daft Punk feat. Pharrell", null)]
        [InlineData("Queen", null)]
        [InlineData("", null)]
        [InlineData(null, null)]
        public void FindArtist_ByFoldedName_FirstWinsOnDuplicates(string? name, string? expected)
        {
            Catalog.FindArtist(name).Should().Be(expected);
        }

        [Theory]
        [InlineData("discovery", "daft punk", "b1")]
        [InlineData("Greatest Hits", "queen", "b2")]
        [InlineData("Greatest Hits", "Abba", "b3")]
        [InlineData("Greatest Hits", "Daft Punk", null)]
        [InlineData("Random Access Memories", "Daft Punk", null)]
        [InlineData("Discovery", "", null)]
        [InlineData("", "Daft Punk", null)]
        public void FindAlbum_NeedsTitleAndACreditedArtist(string? title, string? artist, string? expected)
        {
            Catalog.FindAlbum(title, artist).Should().Be(expected);
        }

        [Fact]
        public void ArtistCount_CountsDistinctFoldedNames_SkipsBlank()
        {
            Catalog.ArtistCount.Should().Be(2);
            CatalogSnapshot.Empty.ArtistCount.Should().Be(0);
            CatalogSnapshot.Empty.FindArtist("Beyoncé").Should().BeNull();
            CatalogSnapshot.Empty.FindAlbum("Discovery", "Daft Punk").Should().BeNull();
        }

        [Fact]
        public void CatalogEntries_CarryTheirFields_NullNamesBecomeEmpty()
        {
            var artist = new CatalogArtist("id", null);
            artist.Id.Should().Be("id");
            artist.Name.Should().BeEmpty();

            var album = new CatalogAlbum("id", null, Array.Empty<string>());
            album.Title.Should().BeEmpty();
            album.Artists.Should().BeEmpty();
        }
    }
}
