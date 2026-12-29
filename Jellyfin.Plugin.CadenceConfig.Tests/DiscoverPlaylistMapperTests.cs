using System.Linq;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Deezer;
using Jellyfin.Plugin.CadenceConfig.Discover;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class DiscoverPlaylistMapperTests
    {
        [Fact]
        public void Shelf_ChartFirst_ThenEditorial_DistinctById()
        {
            var chart = new[] { new DeezerCatalogPlaylist { Id = 1, Title = "c1" }, new DeezerCatalogPlaylist { Id = 2, Title = "c2" }, new DeezerCatalogPlaylist { Id = 1, Title = "c1 again" } };
            var editorial = new[] { new DeezerCatalogPlaylist { Id = 2, Title = "e2" }, new DeezerCatalogPlaylist { Id = 3, Title = "e3" } };

            var shelf = DiscoverPlaylistMapper.Shelf(chart, editorial);

            shelf.Select(p => p.Title).Should().Equal("c1", "c2", "e3");
        }

        [Fact]
        public void Map_NotFollowing()
        {
            var playlist = new DeezerCatalogPlaylist { Id = 1282495565, Title = "Road Trip", PictureMedium = "p", NbTracks = 42, User = new DeezerUser { Name = "Editor" } };

            var card = DiscoverPlaylistMapper.Map(playlist, null);

            card.DeezerId.Should().Be("1282495565");
            card.Title.Should().Be("Road Trip");
            card.Picture.Should().Be("p");
            card.TrackCount.Should().Be(42);
            card.Creator.Should().Be("Editor");
            card.Following.Should().BeFalse();
            card.JellyfinPlaylistId.Should().BeNull();
        }

        [Fact]
        public void Map_Following_CarriesTheCompactJellyfinId()
        {
            var card = DiscoverPlaylistMapper.Map(new DeezerCatalogPlaylist { Id = 5 }, "0f8fad5b-d9cb-469f-a165-70867728950e");

            card.Following.Should().BeTrue();
            card.JellyfinPlaylistId.Should().Be("0f8fad5bd9cb469fa16570867728950e");
            card.Title.Should().BeEmpty();
            card.Creator.Should().BeNull();
        }

        [Theory]
        [InlineData(null, null)]
        [InlineData("", null)]
        [InlineData("0f8fad5bd9cb469fa16570867728950e", "0f8fad5bd9cb469fa16570867728950e")]
        [InlineData("0f8fad5b-d9cb-469f-a165-70867728950e", "0f8fad5bd9cb469fa16570867728950e")]
        [InlineData("not-a-guid", "not-a-guid")]
        public void CompactId_NormalizesGuids_PassesOthers(string? raw, string? expected)
        {
            DiscoverPlaylistMapper.CompactId(raw).Should().Be(expected);
        }
    }
}
