using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Community;
using Jellyfin.Plugin.CadenceConfig.Ratings;
using Jellyfin.Plugin.CadenceConfig.Shelf;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class CommunityFeedTests
    {
        private static readonly Guid Alice = Guid.NewGuid();
        private static readonly Guid Bob = Guid.NewGuid();
        private static readonly Guid Carol = Guid.NewGuid();
        private static readonly Guid Hog1 = Guid.NewGuid();
        private static readonly Guid Hog2 = Guid.NewGuid();
        private static readonly Guid Dune = Guid.NewGuid();

        private static readonly Dictionary<Guid, string> Names = new() { [Alice] = "alice", [Bob] = "bob", [Carol] = "carol" };

        private static DateTimeOffset Day(int day) => new(2026, 12, day, 0, 0, 0, TimeSpan.Zero);

        /// <summary>Hogfather has two parts (Hog1, Hog2); Dune is a loose file.</summary>
        private static ReaderStateRow Row(Guid user, Guid item, bool played = false, long position = 0, int? day = null)
        {
            var album = item == Dune ? null : "Hogfather";
            var name = item == Hog1 ? "01" : item == Hog2 ? "02" : "Dune";
            return new ReaderStateRow(user, Names[user], item, album, name, item == Hog2 ? 2 : item == Hog1 ? 1 : null, "Author", played, position, day == null ? null : Day(day.Value));
        }

        /// <summary>Every user × every part, untouched — what plumbing emits for readers who never pressed play.</summary>
        private static List<ReaderStateRow> Untouched(params Guid[] users) =>
            users.SelectMany(u => new[] { Row(u, Hog1), Row(u, Hog2), Row(u, Dune) }).ToList();

        private static IReadOnlyList<CommunityItem> Build(IEnumerable<ReaderStateRow> rows, IEnumerable<BookRating>? ratings = null, IEnumerable<ShelfEntry>? shelf = null) =>
            CommunityFeed.Build(rows.ToList(), ratings ?? Array.Empty<BookRating>(), shelf ?? Array.Empty<ShelfEntry>(), Names);

        [Fact]
        public void Finished_EveryPartPlayed_OneItemPerBook_ReadersCounted_AtIsTheLatestDate()
        {
            var rows = new[]
            {
                Row(Alice, Hog1, played: true, day: 1), Row(Alice, Hog2, played: true, day: 3),
                Row(Bob, Hog1, played: true, day: 5), Row(Bob, Hog2, played: true, day: 2),
                Row(Carol, Dune),
            };

            var items = Build(rows);

            var item = items.Should().ContainSingle().Subject;
            item.Kind.Should().Be(CommunityKind.Finished);
            item.Book.ItemId.Should().Be(Hog1);
            item.Book.Title.Should().Be("Hogfather");
            item.Readers.Should().Be(2);
            item.UserIds.Should().BeEquivalentTo(new[] { Alice, Bob });
            item.UserName.Should().BeNull();
            item.Rating.Should().BeNull();
            item.At.Should().Be(Day(5));
        }

        [Fact]
        public void Reading_StartedButNotFinished_APositionOrAPlayedPartCounts_UntouchedReadersDoNot()
        {
            var rows = Untouched(Carol).Concat(new[]
            {
                Row(Alice, Hog1, position: 1000, day: 4), Row(Alice, Hog2),
                Row(Bob, Hog1, played: true, day: 6), Row(Bob, Hog2),
            });

            var items = Build(rows);

            var item = items.Should().ContainSingle().Subject;
            item.Kind.Should().Be(CommunityKind.Reading);
            item.Readers.Should().Be(2);
            item.At.Should().Be(Day(6));
        }

        [Fact]
        public void FinishedAndReading_AreSeparateItemsForTheSameBook()
        {
            var rows = new[]
            {
                Row(Alice, Hog1, played: true, day: 1), Row(Alice, Hog2, played: true, day: 2),
                Row(Bob, Hog1, position: 5, day: 3), Row(Bob, Hog2),
            };

            var items = Build(rows);

            items.Select(i => i.Kind).Should().BeEquivalentTo(new[] { CommunityKind.Finished, CommunityKind.Reading });
            items.Single(i => i.Kind == CommunityKind.Finished).UserIds.Should().Equal(Alice);
            items.Single(i => i.Kind == CommunityKind.Reading).UserIds.Should().Equal(Bob);
        }

        [Fact]
        public void ALooseFilePlayed_IsFinished()
        {
            var items = Build(new[] { Row(Alice, Dune, played: true, day: 2) });

            items.Should().ContainSingle(i => i.Kind == CommunityKind.Finished && i.Book.ItemId == Dune && i.Book.Title == "Dune");
        }

        [Fact]
        public void Rated_OnePerUserAndBook_NamedAndStarred_AnyPartOfTheBookResolves()
        {
            var ratings = new[]
            {
                new BookRating { UserId = Alice, ItemId = Hog1, Rating = 5, RatedAt = Day(3) },
                new BookRating { UserId = Bob, ItemId = Hog2, Rating = 2, RatedAt = Day(4) },
                new BookRating { UserId = Alice, ItemId = Dune, Rating = 4, RatedAt = Day(1) },
            };

            var items = Build(Untouched(Alice, Bob), ratings);

            items.Should().HaveCount(3).And.OnlyContain(i => i.Kind == CommunityKind.Rated && i.Readers == 1);
            var bob = items.Single(i => i.UserIds.Single() == Bob);
            bob.UserName.Should().Be("bob");
            bob.Rating.Should().Be(2);
            bob.Book.ItemId.Should().Be(Hog1, "a rating on any part is a rating of the book");
            bob.At.Should().Be(Day(4));
        }

        [Fact]
        public void Rated_SkipsUnknownBooks_AndUsersJellyfinNoLongerLists()
        {
            var ratings = new[]
            {
                new BookRating { UserId = Alice, ItemId = Guid.NewGuid(), Rating = 5, RatedAt = Day(3) },
                new BookRating { UserId = Guid.NewGuid(), ItemId = Dune, Rating = 5, RatedAt = Day(3) },
            };

            Build(Untouched(Alice), ratings).Should().BeEmpty();
        }

        [Fact]
        public void Shelved_OnePerUserAndBook_SkippedWhenThatUserHasStartedOrFinishedTheBook()
        {
            var rows = Untouched(Carol).Concat(new[]
            {
                Row(Alice, Hog1, played: true, day: 1), Row(Alice, Hog2, played: true, day: 2), Row(Alice, Dune),
                Row(Bob, Hog1, position: 9, day: 3), Row(Bob, Hog2), Row(Bob, Dune),
            });
            var shelf = new[]
            {
                new ShelfEntry { UserId = Alice, ItemId = Hog1, AddedAt = Day(10) },
                new ShelfEntry { UserId = Bob, ItemId = Hog1, AddedAt = Day(10) },
                new ShelfEntry { UserId = Carol, ItemId = Hog1, AddedAt = Day(10) },
                new ShelfEntry { UserId = Alice, ItemId = Dune, AddedAt = Day(11) },
                new ShelfEntry { UserId = Guid.NewGuid(), ItemId = Dune, AddedAt = Day(12) },
                new ShelfEntry { UserId = Carol, ItemId = Guid.NewGuid(), AddedAt = Day(12) },
            };

            var items = Build(rows, shelf: shelf);

            var shelved = items.Where(i => i.Kind == CommunityKind.Shelved).ToList();
            shelved.Should().HaveCount(2);
            shelved.Should().ContainSingle(i => i.UserIds.Single() == Carol && i.Book.ItemId == Hog1 && i.UserName == "carol" && i.At == Day(10));
            shelved.Should().ContainSingle(i => i.UserIds.Single() == Alice && i.Book.ItemId == Dune, "Alice never started Dune");
            items.Should().NotContain(i => i.Kind == CommunityKind.Shelved && i.UserIds.Contains(Bob), "reading beats shelving");
        }

        [Fact]
        public void Build_SortsNewestFirst_AndCapsAt20()
        {
            var shelf = Enumerable.Range(1, 25).Select(d => new ShelfEntry { UserId = Alice, ItemId = Guid.NewGuid(), AddedAt = Day(d) }).ToList();
            var rows = shelf.Select(e => new ReaderStateRow(Alice, "alice", e.ItemId, null, "Book " + e.AddedAt.Day, null, null, false, 0, null)).ToList();
            var ratings = new[] { new BookRating { UserId = Bob, ItemId = shelf[0].ItemId, Rating = 3, RatedAt = Day(30) } };

            var items = CommunityFeed.Build(rows, ratings, shelf, Names);

            items.Should().HaveCount(CommunityFeed.MaxItems);
            items[0].Kind.Should().Be(CommunityKind.Rated, "the newest event leads");
            items.Select(i => i.At).Should().BeInDescendingOrder();
            items.Last().At.Should().Be(Day(7), "the 20 newest of 26 survive");
        }

        [Fact]
        public void Build_TiesBreakByTitleThenKind_SoTheOrderIsStable()
        {
            var rows = new[]
            {
                Row(Alice, Hog1, played: true, day: 2), Row(Alice, Hog2, played: true, day: 2),
                Row(Alice, Dune, position: 3, day: 2),
            };
            var ratings = new[] { new BookRating { UserId = Alice, ItemId = Dune, Rating = 1, RatedAt = Day(2) } };

            var items = Build(rows, ratings);

            items.Select(i => (i.Book.Title, i.Kind)).Should().Equal(("Dune", CommunityKind.Reading), ("Dune", CommunityKind.Rated), ("Hogfather", CommunityKind.Finished));
        }

        [Fact]
        public void Build_DropsAFinishedOrReadingItemJellyfinHoldsNoDateFor()
        {
            var rows = new[] { Row(Alice, Hog1, played: true), Row(Alice, Hog2, played: true), Row(Bob, Dune, position: 7) };

            Build(rows).Should().BeEmpty();
        }

        [Fact]
        public void Build_EmptyInputs_EmptyFeed()
        {
            CommunityFeed.Build(Array.Empty<ReaderStateRow>(), Array.Empty<BookRating>(), Array.Empty<ShelfEntry>(), Names).Should().BeEmpty();
        }

        [Fact]
        public void Build_DedupesARatingOrShelfEntryRepeatedForTheSameUserAndBook()
        {
            var ratings = new[]
            {
                new BookRating { UserId = Alice, ItemId = Hog1, Rating = 2, RatedAt = Day(1) },
                new BookRating { UserId = Alice, ItemId = Hog2, Rating = 5, RatedAt = Day(4) },
            };
            var shelf = new[]
            {
                new ShelfEntry { UserId = Bob, ItemId = Hog2, AddedAt = Day(6) },
                new ShelfEntry { UserId = Bob, ItemId = Hog1, AddedAt = Day(5) },
            };

            var items = Build(Untouched(Alice, Bob), ratings, shelf);

            items.Should().HaveCount(2);
            items.Single(i => i.Kind == CommunityKind.Rated).Rating.Should().Be(5, "the latest rating of the book wins");
            items.Single(i => i.Kind == CommunityKind.Shelved).At.Should().Be(Day(5), "the first shelving of the book is when it was shelved");
        }

        [Fact]
        public void IsMine_WhenTheCallerIsAmongTheReaders()
        {
            var item = Build(new[] { Row(Alice, Dune, played: true, day: 1), Row(Bob, Dune, played: true, day: 2) }).Single();

            item.IsMine(Alice).Should().BeTrue();
            item.IsMine(Bob).Should().BeTrue();
            item.IsMine(Carol).Should().BeFalse();
        }
    }
}
