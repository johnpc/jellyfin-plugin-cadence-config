using System;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Api;
using Jellyfin.Plugin.CadenceConfig.Bookmarks;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class BookBookmarkResultTests
    {
        [Fact]
        public void From_WritesEveryIdAs32Hex_LikeJellyfinsItemsEndpoint()
        {
            var stored = new BookBookmark
            {
                Id = Guid.Parse("0f8fad5b-d9cb-469f-a165-70867728950e"),
                UserId = Guid.NewGuid(),
                ItemId = Guid.Parse("3fa85f64-5717-4562-b3fc-2c963f66afa6"),
                PartId = Guid.Parse("7c9e6679-7425-40de-944b-e07fc1f90ae7"),
                PositionSeconds = 42.5,
                GlobalSeconds = 342.5,
                Chapter = "Part 2 of 3",
                Note = "the twist",
                CreatedAt = DateTimeOffset.UnixEpoch,
            };

            var result = BookBookmarkResult.From(stored);

            result.Id.Should().Be("0f8fad5bd9cb469fa16570867728950e");
            result.ItemId.Should().Be("3fa85f6457174562b3fc2c963f66afa6");
            result.PartId.Should().Be("7c9e6679742540de944be07fc1f90ae7");
            result.PositionSeconds.Should().Be(42.5);
            result.GlobalSeconds.Should().Be(342.5);
            result.Chapter.Should().Be("Part 2 of 3");
            result.Note.Should().Be("the twist");
        }

        [Fact]
        public void From_WritesCreatedAtAsRoundTripUtc_ConvertingAnyOffset()
        {
            var local = new DateTimeOffset(2026, 12, 28, 7, 30, 0, TimeSpan.FromHours(-5));

            var result = BookBookmarkResult.From(new BookBookmark { CreatedAt = local, Chapter = null, Note = null });

            result.CreatedAt.Should().Be("2026-12-28T12:30:00.0000000+00:00");
            DateTimeOffset.Parse(result.CreatedAt, null, System.Globalization.DateTimeStyles.RoundtripKind).Should().Be(local);
            result.Chapter.Should().BeNull();
            result.Note.Should().BeNull();
        }
    }
}
