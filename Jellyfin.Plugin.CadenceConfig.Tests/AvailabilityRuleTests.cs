using System.Text.Json;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Discover;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class AvailabilityRuleTests
    {
        [Theory]
        [InlineData("item", LidarrTracking.Unavailable, Availability.OnCadence)]
        [InlineData("item", LidarrTracking.Tracked, Availability.OnCadence)]
        [InlineData(null, LidarrTracking.Tracked, Availability.BeingAdded)]
        [InlineData(null, LidarrTracking.NotTracked, Availability.NotOnCadence)]
        [InlineData(null, LidarrTracking.Unavailable, Availability.NotOnCadence)]
        public void Resolve_OnCadenceWins_ThenTracked_ElseNot(string? itemId, LidarrTracking tracking, Availability expected)
        {
            AvailabilityRule.Resolve(itemId, tracking).Should().Be(expected);
        }

        [Fact]
        public void Availability_SerializesByName_OnTheWire()
        {
            JsonSerializer.Serialize(new DiscoverArtist { Availability = Availability.BeingAdded })
                .Should().Contain("\"Availability\":\"BeingAdded\"");
            JsonSerializer.Serialize(new CoverageTrack { Availability = Availability.NotOnCadence })
                .Should().Contain("\"Availability\":\"NotOnCadence\"");
        }
    }
}
