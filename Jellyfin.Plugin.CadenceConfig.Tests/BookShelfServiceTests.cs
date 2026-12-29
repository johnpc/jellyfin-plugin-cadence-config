using System;
using System.Linq;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Metrics;
using Jellyfin.Plugin.CadenceConfig.Shelf;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class BookShelfServiceTests
    {
        private static readonly Guid Alice = Guid.NewGuid();
        private static readonly Guid Bob = Guid.NewGuid();
        private const string Dune = "3fa85f6457174562b3fc2c963f66afa6";
        private const string Emma = "7c9e6679-7425-40de-944b-e07fc1f90ae7";
        private static readonly DateTimeOffset Now = new(2026, 12, 29, 12, 0, 0, TimeSpan.Zero);
        private readonly MetricsRegistry _metrics = new(CadenceMetrics.All);

        private sealed class MemoryRepository : IBookShelfRepository
        {
            public ShelfEntry[] Stored { get; private set; } = Array.Empty<ShelfEntry>();

            public int Saves { get; private set; }

            public ShelfEntry[] Load() => Stored;

            public void Save(ShelfEntry[] entries)
            {
                Stored = entries;
                Saves++;
            }
        }

        [Fact]
        public void Add_StoresTheBook_StampedNow_AndReportsTheGauge()
        {
            var repo = new MemoryRepository();
            var service = new BookShelfService(repo, () => Now, _metrics);

            var result = service.Add(Alice, Dune);

            result.Outcome.Should().Be(ShelfAddOutcome.Added);
            result.Entry!.ItemId.Should().Be(Guid.Parse(Dune));
            result.Entry.AddedAt.Should().Be(Now);
            result.Entry.UserId.Should().Be(Alice);
            repo.Stored.Should().ContainSingle();
            _metrics.Render().Should().Contain("cadence_shelf_total 1\n", "the stored count is a gauge, set on every write");
            service.ListFor(Alice).Should().ContainSingle(e => e.ItemId == Guid.Parse(Dune));
        }

        [Fact]
        public void Add_IsIdempotent_KeepsTheOriginalAddedAt_AndDoesNotRewrite()
        {
            var repo = new MemoryRepository();
            var clock = Now;
            var service = new BookShelfService(repo, () => clock, _metrics);
            service.Add(Alice, Dune);
            clock = Now.AddDays(3);

            var again = service.Add(Alice, Dune);

            again.Outcome.Should().Be(ShelfAddOutcome.AlreadyOnShelf);
            again.Entry!.AddedAt.Should().Be(Now);
            repo.Saves.Should().Be(1, "re-adding a shelved book must not rewrite the file");
            service.ListFor(Alice).Should().ContainSingle();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("not-a-guid")]
        [InlineData("00000000000000000000000000000000")]
        public void Add_And_Remove_RefuseAMalformedItemId(string? itemId)
        {
            var repo = new MemoryRepository();
            var service = new BookShelfService(repo, () => Now, _metrics);

            var result = service.Add(Alice, itemId);

            result.Outcome.Should().Be(ShelfAddOutcome.InvalidItem);
            result.Entry.Should().BeNull();
            service.Remove(Alice, itemId).Should().BeFalse();
            repo.Saves.Should().Be(0);
        }

        [Fact]
        public void Shelves_AreIsolatedPerUser()
        {
            var repo = new MemoryRepository();
            var service = new BookShelfService(repo, () => Now, _metrics);

            service.Add(Alice, Dune);
            service.Add(Bob, Dune);
            service.Add(Bob, Emma);

            service.ListFor(Alice).Should().ContainSingle();
            service.ListFor(Bob).Should().HaveCount(2);
            _metrics.Render().Should().Contain("cadence_shelf_total 3\n");
        }

        [Fact]
        public void Remove_TakesOnlyTheCallersEntry_AndIsIdempotent()
        {
            var repo = new MemoryRepository();
            var service = new BookShelfService(repo, () => Now, _metrics);
            service.Add(Alice, Dune);
            service.Add(Bob, Dune);
            var savesBefore = repo.Saves;

            service.Remove(Alice, Dune).Should().BeTrue();
            service.Remove(Alice, Dune).Should().BeTrue();

            service.ListFor(Alice).Should().BeEmpty();
            service.ListFor(Bob).Should().ContainSingle();
            repo.Saves.Should().Be(savesBefore + 1, "a second remove of an unshelved book must not rewrite the file");
            _metrics.Render().Should().Contain("cadence_shelf_total 1\n");
        }

        [Fact]
        public void AddMany_AddsTheMissingInOneWrite_AndReturnsTheWholeShelfNewestFirst()
        {
            var repo = new MemoryRepository();
            var clock = Now;
            var service = new BookShelfService(repo, () => clock, _metrics);
            service.Add(Alice, Dune);
            clock = Now.AddHours(1);

            var result = service.AddMany(Alice, new[] { Dune, Emma, Emma });

            result.Outcome.Should().Be(ShelfAddManyOutcome.Saved);
            result.Shelf.Select(e => e.ItemId).Should().Equal(Guid.Parse(Emma), Guid.Parse(Dune));
            result.Shelf[1].AddedAt.Should().Be(Now, "the book already on the shelf keeps its AddedAt");
            result.Shelf[0].AddedAt.Should().Be(clock);
            repo.Saves.Should().Be(2, "one write for the whole batch");
            _metrics.Render().Should().Contain("cadence_shelf_total 2\n");
        }

        [Fact]
        public void AddMany_WithNothingNew_ReturnsTheShelfWithoutWriting()
        {
            var repo = new MemoryRepository();
            var service = new BookShelfService(repo, () => Now, _metrics);
            service.Add(Alice, Dune);

            var result = service.AddMany(Alice, new[] { Dune });
            var empty = service.AddMany(Alice, null);

            result.Outcome.Should().Be(ShelfAddManyOutcome.Saved);
            result.Shelf.Should().ContainSingle();
            empty.Outcome.Should().Be(ShelfAddManyOutcome.Saved);
            empty.Shelf.Should().ContainSingle();
            repo.Saves.Should().Be(1);
        }

        [Fact]
        public void AddMany_IsAllOrNothing_WhenAnyIdIsMalformed()
        {
            var repo = new MemoryRepository();
            var service = new BookShelfService(repo, () => Now, _metrics);

            var result = service.AddMany(Alice, new[] { Dune, "not-a-guid", Emma });

            result.Outcome.Should().Be(ShelfAddManyOutcome.InvalidItem);
            result.Shelf.Should().BeEmpty();
            repo.Saves.Should().Be(0);
            service.ListFor(Alice).Should().BeEmpty();
        }

        [Fact]
        public void AddMany_RefusesMoreThanTheCap_WithoutWriting()
        {
            var repo = new MemoryRepository();
            var service = new BookShelfService(repo, () => Now, _metrics);
            var atCap = Enumerable.Range(0, BookShelfService.MaxBatch).Select(_ => Guid.NewGuid().ToString("N")).ToArray();
            var overCap = atCap.Append(Guid.NewGuid().ToString("N")).ToArray();

            var tooMany = service.AddMany(Alice, overCap);
            var justRight = service.AddMany(Alice, atCap);

            tooMany.Outcome.Should().Be(ShelfAddManyOutcome.TooMany);
            tooMany.Shelf.Should().BeEmpty();
            justRight.Outcome.Should().Be(ShelfAddManyOutcome.Saved);
            justRight.Shelf.Should().HaveCount(BookShelfService.MaxBatch);
            repo.Saves.Should().Be(1);
        }
    }
}
