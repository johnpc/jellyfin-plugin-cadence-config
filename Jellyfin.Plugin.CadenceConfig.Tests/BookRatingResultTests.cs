using System;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Api;
using Jellyfin.Plugin.CadenceConfig.Ratings;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class BookRatingResultTests
    {
        [Fact]
        public void From_WritesTheItemIdAs32Hex_LikeJellyfinsItemsEndpoint()
        {
            var item = Guid.Parse("3fa85f64-5717-4562-b3fc-2c963f66afa6");

            var result = BookRatingResult.From(new BookRating { ItemId = item, Rating = 4, RatedAt = DateTimeOffset.UnixEpoch });

            result.ItemId.Should().Be("3fa85f6457174562b3fc2c963f66afa6");
            result.Rating.Should().Be(4);
        }

        [Fact]
        public void From_WritesRatedAtAsRoundTripUtc_ConvertingAnyOffset()
        {
            var local = new DateTimeOffset(2026, 12, 28, 7, 30, 0, TimeSpan.FromHours(-5));

            var result = BookRatingResult.From(new BookRating { ItemId = Guid.NewGuid(), Rating = 1, RatedAt = local });

            result.RatedAt.Should().Be("2026-12-28T12:30:00.0000000+00:00");
            DateTimeOffset.Parse(result.RatedAt, null, System.Globalization.DateTimeStyles.RoundtripKind).Should().Be(local);
        }
    }
}
