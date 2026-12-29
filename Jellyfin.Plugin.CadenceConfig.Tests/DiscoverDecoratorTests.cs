using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Deezer;
using Jellyfin.Plugin.CadenceConfig.Discover;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class DiscoverDecoratorTests
    {
        private static readonly CatalogSnapshot Catalog = new(
            new[] { new CatalogArtist("art-dp", "Daft Punk"), new CatalogArtist("art-q", "Queen") },
            new[] { new CatalogAlbum("alb-disc", "Discovery", new[] { "Daft Punk" }) });

        private static readonly LidarrArtistIndex Lidarr = LidarrArtistIndex.From(new[] { "Daft Punk", "Beyoncé" });

        [Fact]
        public void Artist_OnCadence_CarriesTheJellyfinId()
        {
            var card = DiscoverDecorator.Artist(new DeezerCatalogArtist { Id = 27, Name = "daft punk", PictureMedium = "p" }, Catalog, Lidarr);

            card.DeezerId.Should().Be("27");
            card.Name.Should().Be("daft punk");
            card.Picture.Should().Be("p");
            card.Availability.Should().Be(Availability.OnCadence);
            card.JellyfinArtistId.Should().Be("art-dp");
        }

        [Fact]
        public void Artist_TrackedByLidarrButNotOnCadence_IsBeingAdded()
        {
            var card = DiscoverDecorator.Artist(new DeezerCatalogArtist { Id = 145, Name = "Beyonce" }, Catalog, Lidarr);

            card.Availability.Should().Be(Availability.BeingAdded);
            card.JellyfinArtistId.Should().BeNull();
        }

        [Fact]
        public void Artist_UnknownEverywhere_IsNotOnCadence_AndNullNameIsEmpty()
        {
            var card = DiscoverDecorator.Artist(new DeezerCatalogArtist { Id = 1, Name = null }, Catalog, Lidarr);

            card.Name.Should().BeEmpty();
            card.Availability.Should().Be(Availability.NotOnCadence);
        }

        [Fact]
        public void Album_OnCadence_CarriesAlbumAndArtistIds_AndNormalizesTheDate()
        {
            var album = new DeezerCatalogAlbum
            {
                Id = 302127,
                Title = "Discovery",
                CoverMedium = "c",
                ReleaseDate = "2001-03-07",
                Artist = new DeezerCatalogArtist { Name = "Daft Punk" },
            };

            var card = DiscoverDecorator.Album(album, null, Catalog, Lidarr);

            card.DeezerId.Should().Be("302127");
            card.Title.Should().Be("Discovery");
            card.Artist.Should().Be("Daft Punk");
            card.Cover.Should().Be("c");
            card.ReleaseDate.Should().Be("2001-03-07");
            card.Availability.Should().Be(Availability.OnCadence);
            card.JellyfinAlbumId.Should().Be("alb-disc");
            card.JellyfinArtistId.Should().Be("art-dp");
        }

        [Fact]
        public void Album_ByATrackedArtist_IsBeingAdded_EvenWhenTheArtistIsOnCadence()
        {
            var album = new DeezerCatalogAlbum { Id = 1, Title = "Random Access Memories", Artist = new DeezerCatalogArtist { Name = "Daft Punk" } };

            var card = DiscoverDecorator.Album(album, null, Catalog, Lidarr);

            card.Availability.Should().Be(Availability.BeingAdded);
            card.JellyfinAlbumId.Should().BeNull();
            card.JellyfinArtistId.Should().Be("art-dp", "the artist page exists even if this album is not there yet");
        }

        [Fact]
        public void Album_FromADiscography_UsesTheNamedArtist()
        {
            var album = new DeezerCatalogAlbum { Id = 2, Title = "The Works", ReleaseDate = "0000-00-00" };

            var card = DiscoverDecorator.Album(album, "Queen", Catalog, Lidarr);

            card.Artist.Should().Be("Queen");
            card.ReleaseDate.Should().BeNull("Deezer's placeholder date is not a date");
            card.Availability.Should().Be(Availability.NotOnCadence);
            card.JellyfinArtistId.Should().Be("art-q");
        }

        [Fact]
        public void Album_WithNoArtistAnywhere_IsEmptyArtist_NotOnCadence()
        {
            var card = DiscoverDecorator.Album(new DeezerCatalogAlbum { Id = 3, Title = null }, null, Catalog, LidarrArtistIndex.Unavailable);

            card.Title.Should().BeEmpty();
            card.Artist.Should().BeEmpty();
            card.Availability.Should().Be(Availability.NotOnCadence);
        }
    }
}
