using System;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Ratings;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class BookRatingStoreTests
    {
        private static readonly Guid Alice = Guid.NewGuid();
        private static readonly Guid Bob = Guid.NewGuid();
        private static readonly Guid Dune = Guid.NewGuid();
        private static readonly Guid Emma = Guid.NewGuid();

        private static BookRating R(Guid user, Guid item, int stars, int day) =>
            new() { UserId = user, ItemId = item, Rating = stars, RatedAt = new DateTimeOffset(2026, 12, day, 0, 0, 0, TimeSpan.Zero) };

        [Theory]
        [InlineData(0, false)]
        [InlineData(1, true)]
        [InlineData(3, true)]
        [InlineData(5, true)]
        [InlineData(6, false)]
        [InlineData(-1, false)]
        public void IsValidRating_IsOneToFiveInclusive(int rating, bool valid)
        {
            BookRatingStore.IsValidRating(rating).Should().Be(valid);
        }

        [Fact]
        public void ForUser_ReturnsOnlyThatUser_MostRecentFirst()
        {
            var all = new[] { R(Alice, Dune, 4, 1), R(Bob, Dune, 2, 2), R(Alice, Emma, 5, 3) };

            var alice = BookRatingStore.ForUser(all, Alice);

            alice.Should().HaveCount(2);
            alice[0].ItemId.Should().Be(Emma);
            alice[1].ItemId.Should().Be(Dune);
            BookRatingStore.ForUser(null, Alice).Should().BeEmpty();
        }

        [Fact]
        public void Upsert_ReplacesTheSameUserItem_KeepsOtherUsersAndItems()
        {
            var list = BookRatingStore.Upsert(null, R(Alice, Dune, 3, 1));
            list = BookRatingStore.Upsert(list, R(Bob, Dune, 1, 1));
            list = BookRatingStore.Upsert(list, R(Alice, Emma, 5, 1));
            list = BookRatingStore.Upsert(list, R(Alice, Dune, 4, 2));

            list.Should().HaveCount(3);
            BookRatingStore.Find(list, Alice, Dune)!.Rating.Should().Be(4);
            BookRatingStore.Find(list, Bob, Dune)!.Rating.Should().Be(1);
            BookRatingStore.Find(list, Alice, Emma)!.Rating.Should().Be(5);
            BookRatingStore.Find(list, Bob, Emma).Should().BeNull();
            BookRatingStore.Find(null, Bob, Emma).Should().BeNull();
        }

        [Fact]
        public void Remove_DropsOnlyThatPair_AndIsANoOpWhenAbsent()
        {
            var list = new[] { R(Alice, Dune, 4, 1), R(Bob, Dune, 2, 1) };

            BookRatingStore.Remove(list, Alice, Dune).Should().ContainSingle(r => r.UserId == Bob);
            BookRatingStore.Remove(list, Alice, Emma).Should().HaveCount(2);
            BookRatingStore.Remove(null, Alice, Dune).Should().BeEmpty();
        }
    }
}
