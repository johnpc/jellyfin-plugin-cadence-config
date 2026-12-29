using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Deezer;
using Jellyfin.Plugin.CadenceConfig.Discover;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class PlaylistCoverageBuilderTests
    {
        private static DeezerTrack Track(string artist, string title, string? album = null) => new()
        {
            Title = title,
            Artist = new DeezerArtist { Name = artist },
            Album = album == null ? null : new DeezerAlbum { Title = album },
        };

        private static Dictionary<TrackKey, string> Library(params (string Artist, string Title, string Id)[] items) =>
            items.ToDictionary(i => new TrackKey(i.Artist, i.Title), i => i.Id);

        [Fact]
        public void Build_CountsOnCadence_ListsMissingArtistsDistinctInOrder_MarksEachTrack()
        {
            var tracks = new[]
            {
                Track("Daft Punk", "One More Time", "Discovery"),
                Track("Queen", "Bohemian Rhapsody"),
                Track("queen", "Somebody To Love"),
                Track("Beyoncé", "Halo"),
                Track("Daft Punk", "Aerodynamic (Remastered)"),
            };
            var library = Library(("Daft Punk", "One More Time", "id-omt"), ("Daft Punk", "Aerodynamic", "id-aero"));

            var coverage = PlaylistCoverageBuilder.Build("42", tracks, library);

            coverage.DeezerId.Should().Be("42");
            coverage.Total.Should().Be(5);
            coverage.OnCadence.Should().Be(2);
            coverage.MissingArtists.Should().Equal("Queen", "Beyoncé");
            coverage.Tracks.Should().HaveCount(5);
            coverage.Tracks[0].Should().BeEquivalentTo(new CoverageTrack { Title = "One More Time", Artist = "Daft Punk", Album = "Discovery", Availability = Availability.OnCadence, ItemId = "id-omt" });
            coverage.Tracks[1].Should().BeEquivalentTo(new CoverageTrack { Title = "Bohemian Rhapsody", Artist = "Queen", Album = null, Availability = Availability.NotOnCadence, ItemId = null });
            coverage.Tracks[4].ItemId.Should().Be("id-aero", "the looser title key matches");
        }

        [Fact]
        public void Build_CapsTracksAt100_AndMissingArtistsAt50_ButCountsEverything()
        {
            var tracks = Enumerable.Range(0, 130).Select(i => Track($"Artist {i}", $"Song {i}")).ToList();

            var coverage = PlaylistCoverageBuilder.Build("1", tracks, new Dictionary<TrackKey, string>());

            coverage.Total.Should().Be(130);
            coverage.OnCadence.Should().Be(0);
            coverage.Tracks.Should().HaveCount(PlaylistCoverageBuilder.MaxTracks);
            coverage.MissingArtists.Should().HaveCount(PlaylistCoverageBuilder.MaxMissingArtists);
            coverage.MissingArtists[0].Should().Be("Artist 0");
        }

        [Fact]
        public void Build_TrackWithoutArtistOrTitle_CountsAsNotOnCadence_NamesNoArtist()
        {
            var tracks = new[] { new DeezerTrack { Title = null, Artist = null }, Track(" ", "Untitled") };

            var coverage = PlaylistCoverageBuilder.Build("1", tracks, new Dictionary<TrackKey, string>());

            coverage.Total.Should().Be(2);
            coverage.MissingArtists.Should().BeEmpty();
            coverage.Tracks[0].Title.Should().BeEmpty();
            coverage.Tracks[0].Artist.Should().BeEmpty();
            coverage.Tracks[0].Availability.Should().Be(Availability.NotOnCadence);
        }

        [Fact]
        public void Unknown_IsEmpty()
        {
            var coverage = PlaylistCoverageBuilder.Unknown("99");

            coverage.DeezerId.Should().Be("99");
            coverage.Total.Should().Be(0);
            coverage.OnCadence.Should().Be(0);
            coverage.MissingArtists.Should().BeEmpty();
            coverage.Tracks.Should().BeEmpty();
        }
    }
}
