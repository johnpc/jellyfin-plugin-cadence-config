using System;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Bookmarks;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class BookBookmarksServiceTests
    {
        private static readonly Guid Alice = Guid.NewGuid();
        private static readonly Guid Bob = Guid.NewGuid();
        private static readonly Guid Dune = Guid.NewGuid();
        private static readonly Guid Part = Guid.NewGuid();
        private static readonly Guid NextId = Guid.NewGuid();
        private static readonly DateTimeOffset Now = new(2026, 12, 28, 12, 0, 0, TimeSpan.Zero);

        private sealed class MemoryRepository : IBookBookmarkRepository
        {
            public BookBookmark[] Stored { get; private set; } = Array.Empty<BookBookmark>();

            public int Saves { get; private set; }

            public BookBookmark[] Load() => Stored;

            public void Save(BookBookmark[] bookmarks)
            {
                Stored = bookmarks;
                Saves++;
            }
        }

        private static NewBookmark Input(string? part = null, double pos = 42, double global = 342, string? chapter = "Chapter 4", string? note = null) =>
            new() { PartId = part ?? Part.ToString("N"), PositionSeconds = pos, GlobalSeconds = global, Chapter = chapter, Note = note };

        private static (BookBookmarksService Service, MemoryRepository Repo) Make()
        {
            var repo = new MemoryRepository();
            return (new BookBookmarksService(repo, () => Now, () => NextId), repo);
        }

        [Fact]
        public void Add_StoresAValidBookmark_StampedWithIdAndTime_AndListsItForThatBook()
        {
            var (service, repo) = Make();

            var result = service.Add(Alice, Dune, Input(note: "  the twist  "));

            result.Outcome.Should().Be(AddBookmarkOutcome.Saved);
            var b = result.Bookmark!;
            b.Id.Should().Be(NextId);
            b.UserId.Should().Be(Alice);
            b.ItemId.Should().Be(Dune);
            b.PartId.Should().Be(Part);
            b.PositionSeconds.Should().Be(42);
            b.GlobalSeconds.Should().Be(342);
            b.Chapter.Should().Be("Chapter 4");
            b.Note.Should().Be("the twist");
            b.CreatedAt.Should().Be(Now);
            repo.Saves.Should().Be(1);
            service.ListFor(Alice, Dune).Should().ContainSingle(x => x.Id == NextId);
            service.ListFor(Bob, Dune).Should().BeEmpty();
        }

        [Fact]
        public void Add_RefusesABadPart_WithoutWriting()
        {
            var (service, repo) = Make();

            service.Add(Alice, Dune, Input(part: "nope")).Outcome.Should().Be(AddBookmarkOutcome.InvalidPart);
            service.Add(Alice, Dune, Input(part: string.Empty)).Outcome.Should().Be(AddBookmarkOutcome.InvalidPart);
            repo.Saves.Should().Be(0);
        }

        [Theory]
        [InlineData(-1, 10)]
        [InlineData(10, -1)]
        [InlineData(double.NaN, 10)]
        public void Add_RefusesNegativeOrNonNumericPositions(double pos, double global)
        {
            var (service, repo) = Make();

            service.Add(Alice, Dune, Input(pos: pos, global: global)).Outcome.Should().Be(AddBookmarkOutcome.InvalidPosition);
            repo.Saves.Should().Be(0);
        }

        [Fact]
        public void Add_RefusesOverlongNoteAndChapter()
        {
            var (service, repo) = Make();

            service.Add(Alice, Dune, Input(note: new string('n', BookBookmarkStore.MaxNoteLength + 1))).Outcome.Should().Be(AddBookmarkOutcome.NoteTooLong);
            service.Add(Alice, Dune, Input(chapter: new string('c', BookBookmarkStore.MaxChapterLength + 1))).Outcome.Should().Be(AddBookmarkOutcome.ChapterTooLong);
            repo.Saves.Should().Be(0);
        }

        [Fact]
        public void UpdateNote_ChangesOnlyTheCallersBookmark_BlankClears()
        {
            var (service, repo) = Make();
            var id = service.Add(Alice, Dune, Input(note: "first")).Bookmark!.Id;

            var updated = service.UpdateNote(Alice, Dune, id, "second");
            updated.Outcome.Should().Be(NoteOutcome.Updated);
            updated.Bookmark!.Note.Should().Be("second");
            updated.Bookmark.Id.Should().Be(id);

            service.UpdateNote(Alice, Dune, id, "   ").Bookmark!.Note.Should().BeNull();
            service.UpdateNote(Bob, Dune, id, "mine now").Outcome.Should().Be(NoteOutcome.NotFound);
            service.UpdateNote(Alice, Guid.NewGuid(), id, "wrong book").Outcome.Should().Be(NoteOutcome.NotFound);
            service.UpdateNote(Alice, Dune, id, new string('n', BookBookmarkStore.MaxNoteLength + 1)).Outcome.Should().Be(NoteOutcome.NoteTooLong);
            repo.Stored.Should().ContainSingle(b => b.Note == null);
        }

        [Fact]
        public void Remove_IsIdempotent_AndLeavesOtherUsersAndOtherBooksAlone()
        {
            var (service, repo) = Make();
            var id = service.Add(Alice, Dune, Input()).Bookmark!.Id;

            service.Remove(Bob, Dune, id);
            repo.Stored.Should().ContainSingle("another user cannot delete it");
            service.Remove(Alice, Guid.NewGuid(), id);
            repo.Stored.Should().ContainSingle("the route must name the bookmark's own book");

            service.Remove(Alice, Dune, id);
            repo.Stored.Should().BeEmpty();
            var saves = repo.Saves;

            service.Remove(Alice, Dune, id);
            repo.Saves.Should().Be(saves, "removing an absent bookmark writes nothing");
        }
    }
}
