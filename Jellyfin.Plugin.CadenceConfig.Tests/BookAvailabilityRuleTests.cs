using System.Text.Json;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.BooksDiscover;
using Jellyfin.Plugin.CadenceConfig.Discover;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class BookAvailabilityRuleTests
    {
        [Theory]
        [InlineData("item", false, Availability.OnCadence)]
        [InlineData("item", true, Availability.OnCadence)]
        [InlineData(null, true, Availability.BeingAdded)]
        [InlineData(null, false, Availability.NotOnCadence)]
        public void Resolve_OnCadenceWins_ThenRecentGrab_ElseNot(string? itemId, bool grabbed, Availability expected)
        {
            BookAvailabilityRule.Resolve(itemId, grabbed).Should().Be(expected);
        }

        [Fact]
        public void Book_SerializesAvailabilityAndSourceByName()
        {
            var json = JsonSerializer.Serialize(new DiscoverBook { Availability = Availability.BeingAdded, Source = BookSource.Hardcover });

            json.Should().Contain("\"Availability\":\"BeingAdded\"").And.Contain("\"Source\":\"Hardcover\"");
        }
    }
}
