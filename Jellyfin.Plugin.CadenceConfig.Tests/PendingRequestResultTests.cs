using System;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Api;
using Jellyfin.Plugin.CadenceConfig.Shelf;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class PendingRequestResultTests
    {
        [Fact]
        public void From_CarriesTitleAndAuthor_AndRequestedAtAsRoundTripUtc()
        {
            var local = new DateTimeOffset(2026, 12, 29, 7, 30, 0, TimeSpan.FromHours(-5));

            var result = PendingRequestResult.From(new ShelfRequest { UserId = Guid.NewGuid(), Title = "Dune", Author = "Frank Herbert", RequestedAt = local });

            result.Title.Should().Be("Dune");
            result.Author.Should().Be("Frank Herbert");
            result.RequestedAt.Should().Be("2026-12-29T12:30:00.0000000+00:00");
            System.Text.Json.JsonSerializer.Serialize(result).Should().NotContain("UserId", "the caller is implicit; no user id goes on the wire");
        }

        [Fact]
        public void From_KeepsANullAuthor()
        {
            PendingRequestResult.From(new ShelfRequest { Title = "Meditations", RequestedAt = DateTimeOffset.UnixEpoch }).Author.Should().BeNull();
        }
    }
}
