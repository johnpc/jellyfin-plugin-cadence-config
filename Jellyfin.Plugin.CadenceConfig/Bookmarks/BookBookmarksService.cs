using System;
using Jellyfin.Plugin.CadenceConfig.Api;

namespace Jellyfin.Plugin.CadenceConfig.Bookmarks
{
    /// <summary>
    /// Per-user audiobook bookmarks: list a book's, add one, change its note, remove it. Validates
    /// input, stamps ids and times, and serialises every read-modify-write on one lock so concurrent
    /// writes from two devices can't drop each other.
    /// </summary>
    public sealed class BookBookmarksService
    {
        private readonly IBookBookmarkRepository _repository;
        private readonly Func<DateTimeOffset> _now;
        private readonly Func<Guid> _newId;
        private readonly object _gate = new();

        /// <summary>Initializes a new instance of the <see cref="BookBookmarksService"/> class.</summary>
        /// <param name="repository">The persisted list.</param>
        /// <param name="now">The clock (UTC).</param>
        /// <param name="newId">The id generator.</param>
        public BookBookmarksService(IBookBookmarkRepository repository, Func<DateTimeOffset> now, Func<Guid> newId)
        {
            _repository = repository;
            _now = now;
            _newId = newId;
        }

        /// <summary>The caller's bookmarks in one book, earliest moment first.</summary>
        /// <param name="userId">The caller.</param>
        /// <param name="itemId">The book.</param>
        /// <returns>The caller's bookmarks in that book only.</returns>
        public BookBookmark[] ListFor(Guid userId, Guid itemId)
        {
            lock (_gate)
            {
                return BookBookmarkStore.ForBook(_repository.Load(), userId, itemId);
            }
        }

        /// <summary>Marks a moment in a book for the caller.</summary>
        /// <param name="userId">The caller.</param>
        /// <param name="itemId">The book.</param>
        /// <param name="input">What to store.</param>
        /// <returns>The outcome, with the stored bookmark when saved.</returns>
        public AddBookmarkResult Add(Guid userId, Guid itemId, NewBookmark input)
        {
            var outcome = Validate(input, out var part);
            if (outcome != AddBookmarkOutcome.Saved)
            {
                return new AddBookmarkResult(outcome, null);
            }

            var stored = new BookBookmark
            {
                Id = _newId(),
                UserId = userId,
                ItemId = itemId,
                PartId = part,
                PositionSeconds = input.PositionSeconds,
                GlobalSeconds = input.GlobalSeconds,
                Chapter = BookBookmarkStore.NormaliseNote(input.Chapter),
                Note = BookBookmarkStore.NormaliseNote(input.Note),
                CreatedAt = _now(),
            };
            lock (_gate)
            {
                _repository.Save(BookBookmarkStore.Add(_repository.Load(), stored));
            }

            return new AddBookmarkResult(AddBookmarkOutcome.Saved, stored);
        }

        /// <summary>Replaces the note on one of the caller's bookmarks (blank clears it).</summary>
        /// <param name="userId">The caller.</param>
        /// <param name="itemId">The book.</param>
        /// <param name="id">The bookmark.</param>
        /// <param name="note">The new note.</param>
        /// <returns>The outcome, with the bookmark as now stored when updated.</returns>
        public NoteResult UpdateNote(Guid userId, Guid itemId, Guid id, string? note)
        {
            if (!BookBookmarkStore.IsValidNote(note))
            {
                return new NoteResult(NoteOutcome.NoteTooLong, null);
            }

            var normalised = BookBookmarkStore.NormaliseNote(note);
            lock (_gate)
            {
                var all = _repository.Load();
                if (BookBookmarkStore.Find(all, userId, itemId, id) == null)
                {
                    return new NoteResult(NoteOutcome.NotFound, null);
                }

                var after = BookBookmarkStore.WithNote(all, id, normalised);
                _repository.Save(after);
                return new NoteResult(NoteOutcome.Updated, BookBookmarkStore.Find(after, userId, itemId, id));
            }
        }

        /// <summary>Removes one of the caller's bookmarks in a book. Idempotent; someone else's bookmark, or one in another book, is left alone.</summary>
        /// <param name="userId">The caller.</param>
        /// <param name="itemId">The book.</param>
        /// <param name="id">The bookmark.</param>
        public void Remove(Guid userId, Guid itemId, Guid id)
        {
            lock (_gate)
            {
                var before = _repository.Load();
                var after = BookBookmarkStore.Remove(before, userId, itemId, id);
                if (after.Length != before.Length)
                {
                    _repository.Save(after);
                }
            }
        }

        private static AddBookmarkOutcome Validate(NewBookmark input, out Guid part)
        {
            part = ItemIds.Parse(input.PartId) ?? Guid.Empty;
            if (part == Guid.Empty)
            {
                return AddBookmarkOutcome.InvalidPart;
            }

            if (!BookBookmarkStore.IsValidSeconds(input.PositionSeconds) || !BookBookmarkStore.IsValidSeconds(input.GlobalSeconds))
            {
                return AddBookmarkOutcome.InvalidPosition;
            }

            if (!BookBookmarkStore.IsValidChapter(input.Chapter))
            {
                return AddBookmarkOutcome.ChapterTooLong;
            }

            return BookBookmarkStore.IsValidNote(input.Note) ? AddBookmarkOutcome.Saved : AddBookmarkOutcome.NoteTooLong;
        }
    }
}
