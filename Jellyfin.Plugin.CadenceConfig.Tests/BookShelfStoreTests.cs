using System;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Shelf;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class BookShelfStoreTests
    {
        private static readonly Guid Alice = Guid.NewGuid();
        private static readonly Guid Bob = Guid.NewGuid();
        private static readonly Guid Dune = Guid.NewGuid();
        private static readonly Guid Emma = Guid.NewGuid();
        private static readonly Guid Ulysses = Guid.NewGuid();

        private static DateTimeOffset Day(int day) => new(2026, 12, day, 0, 0, 0, TimeSpan.Zero);

        private static ShelfEntry E(Guid user, Guid item, int day) =>
            new() { UserId = user, ItemId = item, AddedAt = Day(day) };

        [Fact]
        public void ForUser_ReturnsOnlyThatUser_NewestFirst()
        {
            var all = new[] { E(Alice, Dune, 1), E(Bob, Dune, 2), E(Alice, Emma, 3) };

            var alice = BookShelfStore.ForUser(all, Alice);

            alice.Should().HaveCount(2);
            alice[0].ItemId.Should().Be(Emma);
            alice[1].ItemId.Should().Be(Dune);
            BookShelfStore.ForUser(null, Alice).Should().BeEmpty();
        }

        [Fact]
        public void Find_IsPerUserAndItem()
        {
            var all = new[] { E(Alice, Dune, 1), E(Bob, Dune, 2) };

            BookShelfStore.Find(all, Alice, Dune)!.AddedAt.Should().Be(Day(1));
            BookShelfStore.Find(all, Bob, Dune)!.AddedAt.Should().Be(Day(2));
            BookShelfStore.Find(all, Alice, Emma).Should().BeNull();
            BookShelfStore.Find(null, Alice, Dune).Should().BeNull();
        }

        [Fact]
        public void Add_AppendsWhenAbsent_AndReturnsTheExistingEntryWhenPresent()
        {
            var (list, stored, added) = BookShelfStore.Add(null, E(Alice, Dune, 1));
            list.Should().ContainSingle();
            stored.AddedAt.Should().Be(Day(1));
            added.Should().BeTrue();

            var again = BookShelfStore.Add(list, E(Alice, Dune, 9));

            again.Added.Should().BeFalse();
            again.Entries.Should().ContainSingle();
            again.Stored.AddedAt.Should().Be(Day(1), "re-adding never moves the original AddedAt");

            var bob = BookShelfStore.Add(list, E(Bob, Dune, 2));
            bob.Added.Should().BeTrue();
            bob.Entries.Should().HaveCount(2, "the same book on another user's shelf is a different entry");
        }

        [Fact]
        public void AddMany_AddsOnlyTheMissing_OnceEach_StampedAlike_LeavingOthersAlone()
        {
            var before = new[] { E(Alice, Dune, 1), E(Bob, Emma, 2) };

            var after = BookShelfStore.AddMany(before, Alice, new[] { Dune, Emma, Ulysses, Emma }, Day(5));

            after.Should().HaveCount(4);
            BookShelfStore.Find(after, Alice, Dune)!.AddedAt.Should().Be(Day(1), "already shelved stays as it was");
            BookShelfStore.Find(after, Alice, Emma)!.AddedAt.Should().Be(Day(5));
            BookShelfStore.Find(after, Alice, Ulysses)!.AddedAt.Should().Be(Day(5));
            BookShelfStore.Find(after, Bob, Emma)!.AddedAt.Should().Be(Day(2));
            BookShelfStore.AddMany(null, Alice, Array.Empty<Guid>(), Day(5)).Should().BeEmpty();
        }

        [Fact]
        public void Remove_DropsOnlyThatPair_AndIsANoOpWhenAbsent()
        {
            var list = new[] { E(Alice, Dune, 1), E(Bob, Dune, 1) };

            BookShelfStore.Remove(list, Alice, Dune).Should().ContainSingle(e => e.UserId == Bob);
            BookShelfStore.Remove(list, Alice, Emma).Should().HaveCount(2);
            BookShelfStore.Remove(null, Alice, Dune).Should().BeEmpty();
        }
    }
}
