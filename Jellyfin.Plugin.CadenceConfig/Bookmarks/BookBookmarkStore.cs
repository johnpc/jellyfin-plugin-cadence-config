using System;
using System.Collections.Generic;
using System.Linq;

namespace Jellyfin.Plugin.CadenceConfig.Bookmarks
{
    /// <summary>
    /// Pure operations over the persisted bookmark list: a user's bookmarks in one book, add, change a
    /// note, remove. Each mutation returns a NEW array (the caller persists it). Also the validation
    /// rules the wire contract promises (bounds on notes, chapters and positions).
    /// </summary>
    public static class BookBookmarkStore
    {
        /// <summary>The longest note kept, in characters.</summary>
        public const int MaxNoteLength = 2000;

        /// <summary>The longest chapter label kept, in characters.</summary>
        public const int MaxChapterLength = 200;

        /// <summary>Whether a position is storable: a finite, non-negative number of seconds.</summary>
        /// <param name="seconds">The candidate.</param>
        /// <returns>True when storable.</returns>
        public static bool IsValidSeconds(double seconds) => double.IsFinite(seconds) && seconds >= 0;

        /// <summary>Whether a note is storable: absent, or at most <see cref="MaxNoteLength"/> characters.</summary>
        /// <param name="note">The candidate.</param>
        /// <returns>True when storable.</returns>
        public static bool IsValidNote(string? note) => note == null || note.Length <= MaxNoteLength;

        /// <summary>Whether a chapter label is storable: absent, or at most <see cref="MaxChapterLength"/> characters.</summary>
        /// <param name="chapter">The candidate.</param>
        /// <returns>True when storable.</returns>
        public static bool IsValidChapter(string? chapter) => chapter == null || chapter.Length <= MaxChapterLength;

        /// <summary>A note as stored: trimmed, and null when blank — "no note" has one spelling.</summary>
        /// <param name="note">The note as sent.</param>
        /// <returns>The normalised note.</returns>
        public static string? NormaliseNote(string? note)
        {
            var trimmed = note?.Trim();
            return string.IsNullOrEmpty(trimmed) ? null : trimmed;
        }

        /// <summary>Parses an id as sent on the wire (32-hex or dashed); null for anything else, including the empty GUID.</summary>
        /// <param name="raw">The id as sent.</param>
        /// <returns>The id, or null.</returns>
        public static Guid? ParseId(string? raw)
        {
            return Guid.TryParse(raw, out var id) && id != Guid.Empty ? id : null;
        }

        /// <summary>One user's bookmarks in one book, in book order (earliest moment first).</summary>
        /// <param name="all">Every stored bookmark.</param>
        /// <param name="userId">The user.</param>
        /// <param name="itemId">The book.</param>
        /// <returns>That user's bookmarks in that book only.</returns>
        public static BookBookmark[] ForBook(IEnumerable<BookBookmark>? all, Guid userId, Guid itemId)
        {
            return (all ?? Array.Empty<BookBookmark>())
                .Where(b => b.UserId == userId && b.ItemId == itemId)
                .OrderBy(b => b.GlobalSeconds)
                .ThenBy(b => b.CreatedAt)
                .ToArray();
        }

        /// <summary>One of a user's bookmarks by id, or null — another user's bookmark is never found.</summary>
        /// <param name="all">Every stored bookmark.</param>
        /// <param name="userId">The user.</param>
        /// <param name="itemId">The book.</param>
        /// <param name="id">The bookmark.</param>
        /// <returns>The bookmark, or null.</returns>
        public static BookBookmark? Find(IEnumerable<BookBookmark>? all, Guid userId, Guid itemId, Guid id)
        {
            return (all ?? Array.Empty<BookBookmark>())
                .FirstOrDefault(b => b.Id == id && b.UserId == userId && b.ItemId == itemId);
        }

        /// <summary>The list with a bookmark appended.</summary>
        /// <param name="all">Every stored bookmark.</param>
        /// <param name="bookmark">The bookmark to add.</param>
        /// <returns>A new array.</returns>
        public static BookBookmark[] Add(IEnumerable<BookBookmark>? all, BookBookmark bookmark)
        {
            return (all ?? Array.Empty<BookBookmark>()).Append(bookmark).ToArray();
        }

        /// <summary>The list with one bookmark's note replaced (everything else untouched).</summary>
        /// <param name="all">Every stored bookmark.</param>
        /// <param name="id">The bookmark.</param>
        /// <param name="note">The normalised note.</param>
        /// <returns>A new array.</returns>
        public static BookBookmark[] WithNote(IEnumerable<BookBookmark>? all, Guid id, string? note)
        {
            return (all ?? Array.Empty<BookBookmark>())
                .Select(b => b.Id == id ? Copy(b, note) : b)
                .ToArray();
        }

        /// <summary>The list without one of a user's bookmarks. A no-op when absent (or someone else's).</summary>
        /// <param name="all">Every stored bookmark.</param>
        /// <param name="userId">The user.</param>
        /// <param name="id">The bookmark.</param>
        /// <returns>A new array.</returns>
        public static BookBookmark[] Remove(IEnumerable<BookBookmark>? all, Guid userId, Guid id)
        {
            return (all ?? Array.Empty<BookBookmark>())
                .Where(b => !(b.Id == id && b.UserId == userId))
                .ToArray();
        }

        private static BookBookmark Copy(BookBookmark b, string? note)
        {
            return new BookBookmark
            {
                Id = b.Id,
                UserId = b.UserId,
                ItemId = b.ItemId,
                PartId = b.PartId,
                PositionSeconds = b.PositionSeconds,
                GlobalSeconds = b.GlobalSeconds,
                Chapter = b.Chapter,
                Note = note,
                CreatedAt = b.CreatedAt,
            };
        }
    }
}
