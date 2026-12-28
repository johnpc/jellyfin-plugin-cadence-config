using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading.Tasks;
using Jellyfin.Plugin.CadenceConfig.Bookmarks;
using MediaBrowser.Controller.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.CadenceConfig.Api
{
    /// <summary>
    /// <c>/Cadence/Books/{itemId}/Bookmarks</c>: the moments a signed-in user marked inside one
    /// audiobook, with their notes. Caller-scoped — the user comes from the verified token and there
    /// is no userId parameter, so nobody can read or change another user's bookmarks. Thin plumbing
    /// over <see cref="BookBookmarksService"/>.
    /// </summary>
    [ApiController]
    [Authorize]
    [Route("Cadence/Books/{itemId}/Bookmarks")]
    [ExcludeFromCodeCoverage]
    public class BookBookmarksController : ControllerBase
    {
        private const string BadItem = "itemId must be a Jellyfin item id.";
        private readonly IAuthorizationContext _authContext;
        private readonly BookBookmarksService _bookmarks;

        /// <summary>Initializes a new instance of the <see cref="BookBookmarksController"/> class.</summary>
        /// <param name="authContext">Resolves the caller from the request's token.</param>
        /// <param name="bookmarks">The bookmarks service.</param>
        public BookBookmarksController(IAuthorizationContext authContext, BookBookmarksService bookmarks)
        {
            _authContext = authContext;
            _bookmarks = bookmarks;
        }

        /// <summary>The caller's bookmarks in this book, earliest first.</summary>
        /// <param name="itemId">The book's item id.</param>
        /// <returns>200 the bookmarks; 400 a malformed item id.</returns>
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<BookBookmarksResult>> List([FromRoute] string itemId)
        {
            var caller = await CallerAsync().ConfigureAwait(false);
            if (caller == null)
            {
                return Forbid();
            }

            var item = BookBookmarkStore.ParseId(itemId);
            if (item == null)
            {
                return BadRequest(BadItem);
            }

            return new BookBookmarksResult
            {
                Bookmarks = _bookmarks.ListFor(caller.Value, item.Value).Select(BookBookmarkResult.From).ToArray(),
            };
        }

        /// <summary>Marks a moment in this book.</summary>
        /// <param name="itemId">The book's item id.</param>
        /// <param name="body">The part, positions, and optional chapter/note.</param>
        /// <returns>201 the stored bookmark; 400 a malformed id, a negative position, or an over-long note/chapter.</returns>
        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<BookBookmarkResult>> Post([FromRoute] string itemId, [FromBody] BookBookmarkRequest body)
        {
            var caller = await CallerAsync().ConfigureAwait(false);
            if (caller == null)
            {
                return Forbid();
            }

            var item = BookBookmarkStore.ParseId(itemId);
            if (item == null)
            {
                return BadRequest(BadItem);
            }

            var input = new NewBookmark
            {
                PartId = body.PartId,
                PositionSeconds = body.PositionSeconds,
                GlobalSeconds = body.GlobalSeconds,
                Chapter = body.Chapter,
                Note = body.Note,
            };
            var result = _bookmarks.Add(caller.Value, item.Value, input);
            return result.Outcome switch
            {
                AddBookmarkOutcome.Saved => StatusCode(StatusCodes.Status201Created, BookBookmarkResult.From(result.Bookmark!)),
                AddBookmarkOutcome.InvalidPart => BadRequest("PartId must be a Jellyfin item id."),
                AddBookmarkOutcome.InvalidPosition => BadRequest("PositionSeconds and GlobalSeconds must be non-negative numbers."),
                AddBookmarkOutcome.ChapterTooLong => BadRequest($"Chapter must be at most {BookBookmarkStore.MaxChapterLength} characters."),
                _ => BadRequest($"Note must be at most {BookBookmarkStore.MaxNoteLength} characters."),
            };
        }

        /// <summary>Replaces the note on one of the caller's bookmarks (blank clears it).</summary>
        /// <param name="itemId">The book's item id.</param>
        /// <param name="id">The bookmark id.</param>
        /// <param name="body">The note.</param>
        /// <returns>200 the bookmark as now stored; 400 a malformed id or an over-long note; 404 not the caller's bookmark in this book.</returns>
        [HttpPatch("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<BookBookmarkResult>> Patch([FromRoute] string itemId, [FromRoute] string id, [FromBody] BookBookmarkNoteRequest body)
        {
            var caller = await CallerAsync().ConfigureAwait(false);
            if (caller == null)
            {
                return Forbid();
            }

            var item = BookBookmarkStore.ParseId(itemId);
            var bookmark = BookBookmarkStore.ParseId(id);
            if (item == null || bookmark == null)
            {
                return BadRequest("itemId and id must be ids.");
            }

            var result = _bookmarks.UpdateNote(caller.Value, item.Value, bookmark.Value, body.Note);
            return result.Outcome switch
            {
                NoteOutcome.Updated => BookBookmarkResult.From(result.Bookmark!),
                NoteOutcome.NotFound => NotFound(),
                _ => BadRequest($"Note must be at most {BookBookmarkStore.MaxNoteLength} characters."),
            };
        }

        /// <summary>Removes one of the caller's bookmarks. Idempotent.</summary>
        /// <param name="itemId">The book's item id.</param>
        /// <param name="id">The bookmark id.</param>
        /// <returns>204; 400 a malformed id.</returns>
        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Delete([FromRoute] string itemId, [FromRoute] string id)
        {
            var caller = await CallerAsync().ConfigureAwait(false);
            if (caller == null)
            {
                return Forbid();
            }

            var bookmark = BookBookmarkStore.ParseId(id);
            if (BookBookmarkStore.ParseId(itemId) == null || bookmark == null)
            {
                return BadRequest("itemId and id must be ids.");
            }

            _bookmarks.Remove(caller.Value, bookmark.Value);
            return NoContent();
        }

        private async Task<Guid?> CallerAsync()
        {
            var info = await _authContext.GetAuthorizationInfo(Request).ConfigureAwait(false);
            return CallerScope.Resolve(info.UserId, Guid.Empty);
        }
    }
}
