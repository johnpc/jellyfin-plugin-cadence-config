using System.Text.Json;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Deezer;
using Jellyfin.Plugin.CadenceConfig.Grab;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class BulkImportLinesTests
    {
        private static DeezerTrack Track(string? artist, string? title, long id = 0) =>
            new() { Id = id, Title = title, Artist = artist == null ? null : new DeezerArtist { Name = artist } };

        [Fact]
        public void Build_WritesArtistDashTitle_AndDedupes()
        {
            var lines = BulkImportLines.Build(new[]
            {
                Track("Queen", "Bohemian Rhapsody"),
                Track("queen", "bohemian rhapsody"),
                Track("Nirvana", "Lithium"),
            });

            lines.Keys.Should().Equal("Queen - Bohemian Rhapsody", "Nirvana - Lithium");
        }

        [Theory]
        [InlineData("Jay-Z", "99 Problems - Live", "Jay-Z - 99 Problems - Live")]
        [InlineData("a-ha", "Take On Me", "a-ha - Take On Me")]
        [InlineData("Some - Duo", "Song", "Some Duo - Song")]
        public void Build_KeepsNamesIntact_AndSplitsAtTheFirstSpacedDash(string artist, string title, string line)
        {
            // The grabber tags the file with these names: flattening every dash filed Jay-Z under "Jay Z".
            BulkImportLines.Build(new[] { Track(artist, title) }).Keys.Should().Equal(line);
        }

        [Fact]
        public void Request_KeysLengthsAndAlbumsByLine_AndLeavesOutWhatIsUnknown()
        {
            var known = Track("Queen", "Under Pressure");
            known.DurationSeconds = 248.5;
            known.TrackPosition = 11;
            known.Album = new DeezerAlbum { Title = "Hot Space", Artist = "Queen", Year = "1982" };
            var halfKnown = Track("Blur", "Song 2");
            halfKnown.Album = new DeezerAlbum { Title = "Blur" };

            var request = BulkImportRequest.For(new[] { known, halfKnown });

            using var json = JsonDocument.Parse(JsonSerializer.Serialize(request));
            json.RootElement.GetProperty("songs").GetString().Should().Be("Queen - Under Pressure\nBlur - Song 2");
            json.RootElement.GetProperty("playlist_durations").ToString().Should().Be(@"{""Queen - Under Pressure"":248.5}");
            json.RootElement.GetProperty("track_albums").EnumerateObject().Should().ContainSingle()
                .Which.Value.GetProperty("track_number").GetInt32().Should().Be(11);
            json.RootElement.GetProperty("create_playlist").GetBoolean().Should().BeFalse();
        }

        [Fact]
        public void Build_DropsTracksWithoutArtistOrTitle_AndOverlongLines()
        {
            var lines = BulkImportLines.Build(new[]
            {
                Track(null, "Orphan"),
                Track("Someone", null),
                Track("  ", "Blank artist"),
                Track("A", new string('x', 250)),
                Track("Real", "Song"),
            });

            lines.Keys.Should().Equal("Real - Song");
        }
    }
}
