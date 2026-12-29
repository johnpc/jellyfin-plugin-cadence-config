using System;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Api;
using Jellyfin.Plugin.CadenceConfig.Shelf;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class ShelfEntryResultTests
    {
        [Fact]
        public void From_WritesTheItemIdAs32Hex_LikeJellyfinsItemsEndpoint()
        {
            var item = Guid.Parse("3fa85f64-5717-4562-b3fc-2c963f66afa6");

            var result = ShelfEntryResult.From(new ShelfEntry { UserId = Guid.NewGuid(), ItemId = item, AddedAt = DateTimeOffset.UnixEpoch });

            result.ItemId.Should().Be("3fa85f6457174562b3fc2c963f66afa6");
            System.Text.Json.JsonSerializer.Serialize(result).Should().NotContain("UserId", "the caller is implicit; no user id goes on the wire");
        }

        [Fact]
        public void From_WritesAddedAtAsRoundTripUtc_ConvertingAnyOffset()
        {
            var local = new DateTimeOffset(2026, 12, 29, 7, 30, 0, TimeSpan.FromHours(-5));

            var result = ShelfEntryResult.From(new ShelfEntry { ItemId = Guid.NewGuid(), AddedAt = local });

            result.AddedAt.Should().Be("2026-12-29T12:30:00.0000000+00:00");
            DateTimeOffset.Parse(result.AddedAt, null, System.Globalization.DateTimeStyles.RoundtripKind).Should().Be(local);
        }

        [Fact]
        public void BookShelfResult_DefaultsToEmptyLists()
        {
            new BookShelfResult().Books.Should().BeEmpty();
            new BookShelfResult().Pending.Should().BeEmpty();
            System.Text.Json.JsonSerializer.Serialize(new BookShelfResult()).Should().Be("{\"Books\":[],\"Pending\":[]}");
        }
    }
}
