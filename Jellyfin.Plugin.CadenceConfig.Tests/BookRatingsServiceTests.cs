using System;
using System.Collections.Generic;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Metrics;
using Jellyfin.Plugin.CadenceConfig.Ratings;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class BookRatingsServiceTests
    {
        private static readonly Guid Alice = Guid.NewGuid();
        private static readonly Guid Bob = Guid.NewGuid();
        private const string Dune = "3fa85f6457174562b3fc2c963f66afa6";
        private static readonly DateTimeOffset Now = new(2026, 12, 28, 12, 0, 0, TimeSpan.Zero);
        private readonly MetricsRegistry _metrics = new(CadenceMetrics.All);

        private sealed class MemoryRepository : IBookRatingRepository
        {
            public BookRating[] Stored { get; private set; } = Array.Empty<BookRating>();

            public int Saves { get; private set; }

            public BookRating[] Load() => Stored;

            public void Save(BookRating[] ratings)
            {
                Stored = ratings;
                Saves++;
            }
        }

        [Fact]
        public void Rate_StoresAValidRating_StampedNow_And32HexIdsParse()
        {
            var repo = new MemoryRepository();
            var service = new BookRatingsService(repo, () => Now, _metrics);

            var result = service.Rate(Alice, Dune, 4);
            _metrics.Render().Should().Contain("cadence_ratings_total 1\n", "the stored count is a gauge, set on every write");
            service.Clear(Alice, Dune);
            _metrics.Render().Should().Contain("cadence_ratings_total 0\n");
            service.Rate(Alice, Dune, 4);

            result.Outcome.Should().Be(RateOutcome.Saved);
            result.Rating!.Rating.Should().Be(4);
            result.Rating.RatedAt.Should().Be(Now);
            result.Rating.ItemId.Should().Be(Guid.Parse(Dune));
            repo.Stored.Should().ContainSingle();
            service.ListFor(Alice).Should().ContainSingle(r => r.Rating == 4);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(6)]
        public void Rate_RefusesStarsOutsideOneToFive_WithoutWriting(int stars)
        {
            var repo = new MemoryRepository();
            var service = new BookRatingsService(repo, () => Now, _metrics);

            service.Rate(Alice, Dune, stars).Outcome.Should().Be(RateOutcome.InvalidRating);
            repo.Saves.Should().Be(0);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("not-a-guid")]
        [InlineData("00000000000000000000000000000000")]
        public void Rate_And_Clear_RefuseAMalformedItemId(string? itemId)
        {
            var repo = new MemoryRepository();
            var service = new BookRatingsService(repo, () => Now, _metrics);

            service.Rate(Alice, itemId, 3).Outcome.Should().Be(RateOutcome.InvalidItem);
            service.Clear(Alice, itemId).Should().BeFalse();
            repo.Saves.Should().Be(0);
        }

        [Fact]
        public void Ratings_AreIsolatedPerUser_AndReplaceOnRerate()
        {
            var repo = new MemoryRepository();
            var service = new BookRatingsService(repo, () => Now, _metrics);

            service.Rate(Alice, Dune, 2);
            service.Rate(Bob, Dune, 5);
            service.Rate(Alice, Dune, 3);

            service.ListFor(Alice).Should().ContainSingle(r => r.Rating == 3);
            service.ListFor(Bob).Should().ContainSingle(r => r.Rating == 5);
        }

        [Fact]
        public void Clear_RemovesOnlyTheCallersRating_AndIsIdempotent()
        {
            var repo = new MemoryRepository();
            var service = new BookRatingsService(repo, () => Now, _metrics);
            service.Rate(Alice, Dune, 2);
            service.Rate(Bob, Dune, 5);
            var savesBefore = repo.Saves;

            service.Clear(Alice, Dune).Should().BeTrue();
            service.Clear(Alice, Dune).Should().BeTrue();

            service.ListFor(Alice).Should().BeEmpty();
            service.ListFor(Bob).Should().ContainSingle();
            repo.Saves.Should().Be(savesBefore + 1, "a second clear of an unrated item must not rewrite the file");
        }
    }
}
