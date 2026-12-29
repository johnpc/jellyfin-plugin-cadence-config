using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Discover;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class LidarrArtistIndexTests
    {
        [Fact]
        public void From_Null_IsUnavailableForEveryName()
        {
            var index = LidarrArtistIndex.From(null);

            index.Should().BeSameAs(LidarrArtistIndex.Unavailable);
            index.Tracking("Daft Punk").Should().Be(LidarrTracking.Unavailable);
            index.Tracking(null).Should().Be(LidarrTracking.Unavailable);
        }

        [Theory]
        [InlineData("Daft Punk", LidarrTracking.Tracked)]
        [InlineData("daft  punk", LidarrTracking.Tracked)]
        [InlineData("Beyonce", LidarrTracking.Tracked)]
        [InlineData("Queen", LidarrTracking.NotTracked)]
        [InlineData("", LidarrTracking.NotTracked)]
        [InlineData(null, LidarrTracking.NotTracked)]
        public void Tracking_MatchesCaseAndDiacriticsInsensitively(string? name, LidarrTracking expected)
        {
            var index = LidarrArtistIndex.From(new[] { "Daft Punk", "Beyoncé", " " });
            index.Tracking(name).Should().Be(expected);
        }

        [Fact]
        public void From_EmptyAnswer_TracksNothingButIsNotUnavailable()
        {
            LidarrArtistIndex.From(System.Array.Empty<string>()).Tracking("Daft Punk").Should().Be(LidarrTracking.NotTracked);
        }
    }
}
