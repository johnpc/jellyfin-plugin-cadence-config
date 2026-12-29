using System;
using System.Linq;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Shelf;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class ShelfRequestStoreTests
    {
        private static readonly Guid Alice = Guid.NewGuid();
        private static readonly Guid Bob = Guid.NewGuid();

        private static DateTimeOffset Day(int day) => new(2026, 12, day, 0, 0, 0, TimeSpan.Zero);

        private static ShelfRequest R(Guid user, string title, string? author, int day) =>
            new() { UserId = user, Title = title, Author = author, RequestedAt = Day(day) };

        [Fact]
        public void ForUser_ReturnsOnlyThatUser_NewestFirst()
        {
            var all = new[] { R(Alice, "Dune", "Frank Herbert", 1), R(Bob, "Dune", "Frank Herbert", 2), R(Alice, "Emma", "Jane Austen", 3) };

            var alice = ShelfRequestStore.ForUser(all, Alice);

            alice.Select(r => r.Title).Should().Equal("Emma", "Dune");
            ShelfRequestStore.ForUser(null, Alice).Should().BeEmpty();
        }

        [Fact]
        public void Upsert_AppendsANewBook_AndReplacesTheSameBook_SoRequestedAtMoves()
        {
            var one = ShelfRequestStore.Upsert(null, R(Alice, "Dune", "Frank Herbert", 1));
            one.Should().ContainSingle();

            var again = ShelfRequestStore.Upsert(one, R(Alice, "DUNE", "Herbert, Frank", 5));

            again.Should().ContainSingle("the same book under RecentGrabs.KeyOf is one record");
            again[0].RequestedAt.Should().Be(Day(5));
            again[0].Title.Should().Be("DUNE", "the latest request's spelling wins");
            one.Should().ContainSingle().Which.RequestedAt.Should().Be(Day(1), "mutations return new arrays");
        }

        [Fact]
        public void Upsert_KeepsOtherUsersAndOtherBooks()
        {
            var all = new[] { R(Alice, "Dune", "Frank Herbert", 1), R(Bob, "Dune", "Frank Herbert", 2) };

            var result = ShelfRequestStore.Upsert(all, R(Alice, "Dune Messiah", "Frank Herbert", 3));

            result.Should().HaveCount(3);
            ShelfRequestStore.Upsert(result, R(Alice, "Dune", "Frank Herbert", 4)).Should().HaveCount(3);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Upsert_NeverStoresABlankTitle(string? title)
        {
            var all = new[] { R(Alice, "Dune", "Frank Herbert", 1) };

            var result = ShelfRequestStore.Upsert(all, R(Alice, title!, "Someone", 2));

            result.Should().HaveCount(1);
            ShelfRequestStore.Upsert(null, R(Alice, title!, null, 2)).Should().BeEmpty();
        }

        [Fact]
        public void Remove_TakesOnlyThatUsersRequestForThatBook_AndIsANoOpOtherwise()
        {
            var all = new[] { R(Alice, "Dune", "Frank Herbert", 1), R(Bob, "Dune", "Frank Herbert", 2), R(Alice, "Emma", "Jane Austen", 3) };

            var result = ShelfRequestStore.Remove(all, Alice, "DUNE", "Herbert, Frank");

            result.Select(r => (r.UserId, r.Title)).Should().Equal((Bob, "Dune"), (Alice, "Emma"));
            ShelfRequestStore.Remove(all, Alice, "Ulysses", null).Should().HaveCount(3);
            ShelfRequestStore.Remove(all, Alice, " ", null).Should().HaveCount(3, "a blank title names no book");
            ShelfRequestStore.Remove(null, Alice, "Dune", null).Should().BeEmpty();
        }

        [Fact]
        public void Prune_DropsRequestsAtOrPastTheTtl_AndKeepsYoungerOnes()
        {
            var now = Day(31);
            var all = new[]
            {
                R(Alice, "Old", null, 1),
                new ShelfRequest { UserId = Alice, Title = "Edge", RequestedAt = now - ShelfRequestStore.Ttl },
                new ShelfRequest { UserId = Alice, Title = "Fresh", RequestedAt = now - ShelfRequestStore.Ttl + TimeSpan.FromSeconds(1) },
                R(Bob, "Today", null, 31),
            };

            var kept = ShelfRequestStore.Prune(all, now);

            kept.Select(r => r.Title).Should().Equal("Fresh", "Today");
            ShelfRequestStore.Ttl.Should().Be(TimeSpan.FromDays(30));
            ShelfRequestStore.Prune(null, now).Should().BeEmpty();
        }
    }
}
