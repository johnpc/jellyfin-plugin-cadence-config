using System;
using System.Linq;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.BooksDiscover;
using Jellyfin.Plugin.CadenceConfig.Metrics;
using Jellyfin.Plugin.CadenceConfig.Shelf;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class ShelfRequestServiceTests
    {
        private static readonly Guid Alice = Guid.NewGuid();
        private static readonly Guid Bob = Guid.NewGuid();
        private const string DuneId = "3fa85f6457174562b3fc2c963f66afa6";
        private static readonly DateTimeOffset Now = new(2026, 12, 29, 12, 0, 0, TimeSpan.Zero);
        private readonly MetricsRegistry _metrics = new(CadenceMetrics.All);
        private readonly MemoryRequests _requests = new();
        private readonly MemoryShelf _shelfRepo = new();
        private readonly BookShelfService _shelf;
        private DateTimeOffset _clock = Now;

        private static readonly AudiobookSnapshot Library = new(new[]
        {
            new AudiobookEntry(DuneId, "Dune", null, "Frank Herbert", null),
        });

        public ShelfRequestServiceTests()
        {
            _shelf = new BookShelfService(_shelfRepo, () => _clock, _metrics);
        }

        private sealed class MemoryRequests : IShelfRequestRepository
        {
            public ShelfRequest[] Stored { get; private set; } = Array.Empty<ShelfRequest>();

            public int Saves { get; private set; }

            public ShelfRequest[] Load() => Stored;

            public void Save(ShelfRequest[] requests)
            {
                Stored = requests;
                Saves++;
            }
        }

        private sealed class MemoryShelf : IBookShelfRepository
        {
            public ShelfEntry[] Stored { get; private set; } = Array.Empty<ShelfEntry>();

            public ShelfEntry[] Load() => Stored;

            public void Save(ShelfEntry[] entries) => Stored = entries;
        }

        private ShelfRequestService Service() => new(_requests, _shelf, () => _clock, _metrics);

        [Fact]
        public void Record_StoresTheRequestStampedNow_AndReportsTheGauge()
        {
            Service().Record(Alice, " The Martian ", "Andy Weir");

            _requests.Stored.Should().ContainSingle();
            _requests.Stored[0].UserId.Should().Be(Alice);
            _requests.Stored[0].Title.Should().Be("The Martian");
            _requests.Stored[0].Author.Should().Be("Andy Weir");
            _requests.Stored[0].RequestedAt.Should().Be(Now);
            _metrics.Render().Should().Contain("cadence_shelf_requests_pending 1\n");
        }

        [Fact]
        public void Record_Again_RefreshesRequestedAt_WithoutASecondRecord()
        {
            var service = Service();
            service.Record(Alice, "The Martian", "Andy Weir");
            _clock = Now.AddDays(2);

            service.Record(Alice, "the martian", "Weir, Andy");

            _requests.Stored.Should().ContainSingle();
            _requests.Stored[0].RequestedAt.Should().Be(_clock);
            _requests.Saves.Should().Be(2);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("  ")]
        public void Record_And_Remove_IgnoreABlankTitle(string? title)
        {
            var service = Service();

            service.Record(Alice, title, "Someone");

            service.Remove(Alice, title, "Someone").Should().BeFalse();
            _requests.Saves.Should().Be(0);
        }

        [Fact]
        public void Remove_ForgetsOnlyTheCallersRequest_AndIsIdempotent()
        {
            var service = Service();
            service.Record(Alice, "The Martian", "Andy Weir");
            service.Record(Bob, "The Martian", "Andy Weir");
            var savesBefore = _requests.Saves;

            service.Remove(Alice, "The Martian", "Andy Weir").Should().BeTrue();
            service.Remove(Alice, "The Martian", "Andy Weir").Should().BeTrue();

            service.PendingFor(Alice).Should().BeEmpty();
            service.PendingFor(Bob).Should().ContainSingle();
            _requests.Saves.Should().Be(savesBefore + 1, "a second remove must not rewrite the file");
            _metrics.Render().Should().Contain("cadence_shelf_requests_pending 1\n");
        }

        [Fact]
        public void Resolve_ShelvesTheBooksTheLibraryHas_DropsTheirRequests_AndReturnsTheRest()
        {
            var service = Service();
            service.Record(Alice, "Dune", "Frank Herbert");
            _clock = Now.AddHours(1);
            service.Record(Alice, "The Martian", "Andy Weir");
            service.Record(Bob, "Dune", "Frank Herbert");

            var resolution = service.Resolve(Alice, Library);

            resolution.AddedItemIds.Should().Equal(DuneId);
            resolution.Pending.Select(r => r.Title).Should().Equal("The Martian");
            _shelf.ListFor(Alice).Should().ContainSingle(e => e.ItemId == Guid.Parse(DuneId));
            _shelf.ListFor(Bob).Should().BeEmpty("only the caller's requests are resolved");
            service.PendingFor(Alice).Select(r => r.Title).Should().Equal("The Martian");
            service.PendingFor(Bob).Should().ContainSingle();
            _metrics.Render().Should().Contain("cadence_shelf_requests_pending 2\n");
        }

        [Fact]
        public void Resolve_DropsARequestWhoseBookIsAlreadyOnTheShelf_WithoutRewritingTheShelf()
        {
            var service = Service();
            _shelf.Add(Alice, DuneId);
            service.Record(Alice, "Dune", "Frank Herbert");

            var resolution = service.Resolve(Alice, Library);

            resolution.AddedItemIds.Should().Equal(DuneId);
            resolution.Pending.Should().BeEmpty();
            _shelf.ListFor(Alice).Should().ContainSingle().Which.AddedAt.Should().Be(Now);
            _requests.Stored.Should().BeEmpty();
        }

        [Fact]
        public void Resolve_WithNothingToDo_DoesNotWrite_ButReportsTheGauge()
        {
            var service = Service();
            service.Record(Alice, "The Martian", "Andy Weir");
            var savesBefore = _requests.Saves;

            var resolution = service.Resolve(Alice, Library);

            resolution.Added.Should().BeEmpty();
            resolution.Pending.Should().ContainSingle();
            _requests.Saves.Should().Be(savesBefore);
            _metrics.Render().Should().Contain("cadence_shelf_requests_pending 1\n");
        }

        [Fact]
        public void EveryReadModifyWrite_PrunesRequestsOlderThanTheTtl()
        {
            var service = Service();
            service.Record(Alice, "The Martian", "Andy Weir");
            _clock = Now + ShelfRequestStore.Ttl;

            service.PendingFor(Alice).Should().BeEmpty("a 30-day-old request is given up on");
            _requests.Stored.Should().ContainSingle("a plain read does not rewrite the file");

            service.Resolve(Alice, AudiobookSnapshot.Empty).Pending.Should().BeEmpty();
            _requests.Stored.Should().BeEmpty("a read-modify-write persists the prune");
            _metrics.Render().Should().Contain("cadence_shelf_requests_pending 0\n");
        }

        [Fact]
        public void PendingFor_IsNewestFirst_AndPerUser()
        {
            var service = Service();
            service.Record(Alice, "Dune", "Frank Herbert");
            _clock = Now.AddMinutes(5);
            service.Record(Alice, "Emma", "Jane Austen");
            service.Record(Bob, "Ulysses", "James Joyce");

            service.PendingFor(Alice).Select(r => r.Title).Should().Equal("Emma", "Dune");
        }
    }
}
