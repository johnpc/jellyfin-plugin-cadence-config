using System;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.BooksDiscover;
using Jellyfin.Plugin.CadenceConfig.Discover;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class DiscoverBookMapperTests
    {
        private static readonly AudiobookSnapshot Library = new(new[] { new AudiobookEntry("phm-1", "Project Hail Mary", null, "Andy Weir", null) });

        private static CatalogBook Hardcover(string title, string? author) => new()
        {
            Source = BookSource.Hardcover,
            Key = "hc:1",
            Title = title,
            Author = author,
            CoverUrl = "https://img/c.jpg",
            Year = 2021,
            ReleaseDate = "2021-05-04",
            Description = "Grace.",
            Readers = 61234,
            Rating = 4.48,
            RatingsCount = 21345,
            HasAudiobook = true,
            Genres = new[] { "Science Fiction" },
            Url = "https://hardcover.app/books/project-hail-mary",
        };

        [Fact]
        public void Map_CopiesEveryCatalogField_AndMarksOnCadence()
        {
            var card = DiscoverBookMapper.Map(Hardcover("Project Hail Mary", "Andy Weir"), Library, new RecentGrabs(() => DateTimeOffset.UnixEpoch));

            card.Source.Should().Be(BookSource.Hardcover);
            card.Key.Should().Be("hc:1");
            card.Title.Should().Be("Project Hail Mary");
            card.Author.Should().Be("Andy Weir");
            card.Cover.Should().Be("https://img/c.jpg");
            card.Year.Should().Be(2021);
            card.ReleaseDate.Should().Be("2021-05-04");
            card.Readers.Should().Be(61234);
            card.Rating.Should().Be(4.48);
            card.RatingsCount.Should().Be(21345);
            card.HasAudiobook.Should().BeTrue();
            card.Genres.Should().Equal("Science Fiction");
            card.Url.Should().Be("https://hardcover.app/books/project-hail-mary");
            card.Availability.Should().Be(Availability.OnCadence);
            card.JellyfinItemId.Should().Be("phm-1");
        }

        [Fact]
        public void Map_NotOnCadence_ThenBeingAddedAfterAGrab()
        {
            var grabs = new RecentGrabs(() => DateTimeOffset.UnixEpoch);
            var work = Hardcover("The Martian", "Andy Weir");

            var before = DiscoverBookMapper.Map(work, Library, grabs);
            before.Availability.Should().Be(Availability.NotOnCadence);
            before.JellyfinItemId.Should().BeNull();

            grabs.Record("The Martian", "Andy Weir");
            DiscoverBookMapper.Map(work, Library, grabs).Availability.Should().Be(Availability.BeingAdded);
        }

        [Fact]
        public void Detail_CarriesTheDescription()
        {
            var detail = DiscoverBookMapper.Detail(Hardcover("Project Hail Mary", "Andy Weir"), Library, new RecentGrabs(() => DateTimeOffset.UnixEpoch));

            detail.Description.Should().Be("Grace.");
            detail.Availability.Should().Be(Availability.OnCadence);
            detail.Genres.Should().Equal("Science Fiction");
        }
    }
}
