using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Community;
using Jellyfin.Plugin.CadenceConfig.Metrics;
using Jellyfin.Plugin.CadenceConfig.Ratings;
using Jellyfin.Plugin.CadenceConfig.Shelf;
using NSubstitute;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class CommunityServiceTests
    {
        private static readonly Guid Alice = Guid.NewGuid();
        private static readonly Guid Bob = Guid.NewGuid();
        private static readonly Guid Dune = Guid.NewGuid();
        private static readonly Guid Emma = Guid.NewGuid();

        private readonly IReaderStates _states = Substitute.For<IReaderStates>();
        private readonly IBookRatingRepository _ratings = Substitute.For<IBookRatingRepository>();
        private readonly IBookShelfRepository _shelf = Substitute.For<IBookShelfRepository>();
        private readonly MetricsRegistry _metrics = new(CadenceMetrics.All);
        private DateTimeOffset _clock = new(2026, 12, 29, 12, 0, 0, TimeSpan.Zero);

        public CommunityServiceTests()
        {
            _states.UserNames().Returns(new Dictionary<Guid, string> { [Alice] = "alice", [Bob] = "bob" });
            _states.Rows().Returns(new[]
            {
                new ReaderStateRow(Alice, "alice", Dune, null, "Dune", null, "Frank Herbert", true, 0, _clock.AddDays(-1)),
                new ReaderStateRow(Bob, "bob", Dune, null, "Dune", null, "Frank Herbert", false, 0, null),
                new ReaderStateRow(Alice, "alice", Emma, null, "Emma", null, "Jane Austen", false, 0, null),
                new ReaderStateRow(Bob, "bob", Emma, null, "Emma", null, "Jane Austen", false, 0, null),
            });
            _ratings.Load().Returns(Array.Empty<BookRating>());
            _shelf.Load().Returns(new[] { new ShelfEntry { UserId = Bob, ItemId = Emma, AddedAt = _clock.AddDays(-2) } });
        }

        private CommunityService Service() => new(_states, _ratings, _shelf, () => _clock, _metrics);

        [Fact]
        public void ForCaller_BuildsTheFeed_AndStampsMinePerCaller()
        {
            var service = Service();

            var alice = service.ForCaller(Alice).Items;
            var bob = service.ForCaller(Bob).Items;

            alice.Select(i => i.Kind).Should().Equal("Finished", "Shelved");
            alice.Select(i => i.Mine).Should().Equal(true, false);
            bob.Select(i => i.Mine).Should().Equal(false, true);
            alice[1].UserName.Should().Be("bob");
        }

        [Fact]
        public void ForCaller_ReusesTheFeedForFiveMinutes_ThenRebuilds()
        {
            var service = Service();
            service.ForCaller(Alice);
            _clock = _clock.Add(CommunityService.Ttl).AddSeconds(-1);
            service.ForCaller(Bob);

            _states.Received(1).Rows();
            _ratings.Received(1).Load();
            _shelf.Received(1).Load();

            _clock = _clock.AddSeconds(1);
            service.ForCaller(Alice);

            _states.Received(2).Rows();
            _shelf.Received(2).Load();
        }

        [Fact]
        public void Build_ReportsTheFeedSizeAsAGauge()
        {
            Service().ForCaller(Alice);

            _metrics.Render().Should().Contain("cadence_book_community_items 2\n");
        }

        [Fact]
        public void ForCaller_EmptyLibrary_EmptyFeed()
        {
            _states.Rows().Returns(Array.Empty<ReaderStateRow>());

            Service().ForCaller(Alice).Items.Should().BeEmpty();
            _metrics.Render().Should().Contain("cadence_book_community_items 0\n");
        }
    }
}
