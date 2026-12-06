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

            lines.Should().Equal("Queen - Bohemian Rhapsody", "Nirvana - Lithium");
        }

        [Fact]
        public void Build_FlattensDashesInsideNames_SoTheGrabberSplitsAtTheRightDash()
        {
            // The grabber splits "Artist - Title" at the FIRST dash; "Jay-Z - Song" would read as artist "Jay".
            BulkImportLines.Build(new[] { Track("Jay-Z", "99 Problems – Live-ish") })
                .Should().Equal("Jay Z - 99 Problems Live ish");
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

            lines.Should().Equal("Real - Song");
        }
    }
}
