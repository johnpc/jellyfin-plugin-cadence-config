using System;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Bookmarks;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class BookBookmarkStoreTests
    {
        private static readonly Guid Alice = Guid.NewGuid();
        private static readonly Guid Bob = Guid.NewGuid();
        private static readonly Guid Dune = Guid.NewGuid();
        private static readonly Guid Emma = Guid.NewGuid();

        private static BookBookmark B(Guid user, Guid item, double at, int minute = 0, string? note = null) =>
            new()
            {
                Id = Guid.NewGuid(),
                UserId = user,
                ItemId = item,
                PartId = Guid.NewGuid(),
                PositionSeconds = at,
                GlobalSeconds = at,
                Note = note,
                CreatedAt = new DateTimeOffset(2026, 12, 28, 12, minute, 0, TimeSpan.Zero),
            };

        [Theory]
        [InlineData(0, true)]
        [InlineData(42.5, true)]
        [InlineData(-1, false)]
        [InlineData(double.NaN, false)]
        [InlineData(double.PositiveInfinity, false)]
        public void IsValidSeconds_IsFiniteAndNonNegative(double seconds, bool valid)
        {
            BookBookmarkStore.IsValidSeconds(seconds).Should().Be(valid);
        }

        [Fact]
        public void NoteAndChapter_AreBoundedAndNullIsFine()
        {
            BookBookmarkStore.IsValidNote(null).Should().BeTrue();
            BookBookmarkStore.IsValidNote(new string('a', BookBookmarkStore.MaxNoteLength)).Should().BeTrue();
            BookBookmarkStore.IsValidNote(new string('a', BookBookmarkStore.MaxNoteLength + 1)).Should().BeFalse();
            BookBookmarkStore.IsValidChapter(null).Should().BeTrue();
            BookBookmarkStore.IsValidChapter(new string('c', BookBookmarkStore.MaxChapterLength + 1)).Should().BeFalse();
        }

        [Theory]
        [InlineData(null, null)]
        [InlineData("", null)]
        [InlineData("   ", null)]
        [InlineData("  keep this  ", "keep this")]
        public void NormaliseNote_TrimsAndBlankBecomesNull(string? raw, string? expected)
        {
            BookBookmarkStore.NormaliseNote(raw).Should().Be(expected);
        }

        [Fact]
        public void ParseId_AcceptsHexAndDashed_RejectsJunkAndEmpty()
        {
            var id = Guid.NewGuid();
            BookBookmarkStore.ParseId(id.ToString("N")).Should().Be(id);
            BookBookmarkStore.ParseId(id.ToString("D")).Should().Be(id);
            BookBookmarkStore.ParseId("not-an-id").Should().BeNull();
            BookBookmarkStore.ParseId(Guid.Empty.ToString("N")).Should().BeNull();
            BookBookmarkStore.ParseId(null).Should().BeNull();
        }

        [Fact]
        public void ForBook_ReturnsOnlyThatUsersBookmarksInThatBook_InBookOrder()
        {
            var all = new[] { B(Alice, Dune, 300, 1), B(Bob, Dune, 10, 2), B(Alice, Emma, 5, 3), B(Alice, Dune, 42, 4) };

            var mine = BookBookmarkStore.ForBook(all, Alice, Dune);

            mine.Should().HaveCount(2);
            mine[0].GlobalSeconds.Should().Be(42);
            mine[1].GlobalSeconds.Should().Be(300);
            BookBookmarkStore.ForBook(null, Alice, Dune).Should().BeEmpty();
        }

        [Fact]
        public void Find_NeverReturnsAnotherUsersBookmark()
        {
            var bobs = B(Bob, Dune, 10);
            var all = new[] { bobs };

            BookBookmarkStore.Find(all, Bob, Dune, bobs.Id).Should().BeSameAs(bobs);
            BookBookmarkStore.Find(all, Alice, Dune, bobs.Id).Should().BeNull();
            BookBookmarkStore.Find(all, Bob, Emma, bobs.Id).Should().BeNull();
        }

        [Fact]
        public void Add_AppendsWithoutTouchingTheRest()
        {
            var first = B(Alice, Dune, 10);
            var added = B(Alice, Dune, 20);

            var after = BookBookmarkStore.Add(new[] { first }, added);

            after.Should().Equal(first, added);
            BookBookmarkStore.Add(null, added).Should().ContainSingle();
        }

        [Fact]
        public void WithNote_ReplacesOnlyThatBookmarksNote()
        {
            var a = B(Alice, Dune, 10, note: "old");
            var b = B(Alice, Dune, 20, note: "keep");

            var after = BookBookmarkStore.WithNote(new[] { a, b }, a.Id, "new");

            after[0].Note.Should().Be("new");
            after[0].Id.Should().Be(a.Id);
            after[0].PartId.Should().Be(a.PartId);
            after[0].GlobalSeconds.Should().Be(10);
            after[1].Should().BeSameAs(b);
        }

        [Fact]
        public void Remove_DropsTheUsersBookmark_LeavesSomeoneElsesWithTheSameId()
        {
            var mine = B(Alice, Dune, 10);
            var theirs = B(Bob, Dune, 10);

            BookBookmarkStore.Remove(new[] { mine, theirs }, Alice, mine.Id).Should().Equal(theirs);
            BookBookmarkStore.Remove(new[] { mine, theirs }, Alice, theirs.Id).Should().Equal(mine, theirs);
            BookBookmarkStore.Remove(null, Alice, mine.Id).Should().BeEmpty();
        }
    }
}
