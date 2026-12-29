using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading.Tasks;
using Jellyfin.Plugin.CadenceConfig.BooksDiscover;
using Jellyfin.Plugin.CadenceConfig.Shelf;
using MediaBrowser.Controller.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.CadenceConfig.Api
{
    /// <summary>
    /// <c>/Cadence/Books</c>: a signed-in user's own bookshelf — the audiobooks they chose to add — and
    /// the books they asked Cadence for that are still on their way. Caller-scoped — the user comes from the
    /// verified token and there is no userId parameter, so nobody can read or write another user's shelf.
    /// Thin plumbing over <see cref="BookShelfService"/> and <see cref="ShelfRequestService"/>.
    /// </summary>
    [ApiController]
    [Authorize]
    [Route("Cadence/Books")]
    [ExcludeFromCodeCoverage]
    public class BookShelfController : ControllerBase
    {
        private const string BadItemId = "itemId must be a Jellyfin item id.";
        private const string BadTitle = "title is required.";
        private readonly IAuthorizationContext _authContext;
        private readonly BookShelfService _shelf;
        private readonly ShelfRequestService _requests;
        private readonly IAudiobookLibrary _library;

        /// <summary>Initializes a new instance of the <see cref="BookShelfController"/> class.</summary>
        /// <param name="authContext">Resolves the caller from the request's token.</param>
        /// <param name="shelf">The shelf service.</param>
        /// <param name="requests">The requested-books service.</param>
        /// <param name="library">The audiobooks Cadence has, to answer requests against.</param>
        public BookShelfController(IAuthorizationContext authContext, BookShelfService shelf, ShelfRequestService requests, IAudiobookLibrary library)
        {
            _authContext = authContext;
            _shelf = shelf;
            _requests = requests;
            _library = library;
        }

        /// <summary>
        /// Everything on the caller's shelf, most recently added first, plus their requests still waiting.
        /// First, every requested book the library now has is put on the shelf and its request dropped.
        /// </summary>
        /// <returns>The caller's shelf and pending requests.</returns>
        [HttpGet("Shelf")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<ActionResult<BookShelfResult>> List()
        {
            var caller = await CallerAsync().ConfigureAwait(false);
            if (caller == null)
            {
                return Forbid();
            }

            var pending = _requests.Resolve(caller.Value, _library.Snapshot()).Pending;
            return ToResult(_shelf.ListFor(caller.Value), pending);
        }

        /// <summary>Forgets the caller's request for a book. The download itself is not cancelled. Idempotent.</summary>
        /// <param name="title">The book title as requested.</param>
        /// <param name="author">The author as requested, or blank.</param>
        /// <returns>204; 400 a blank title.</returns>
        [HttpDelete("Shelf/Pending")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> DeletePending([FromQuery] string? title, [FromQuery] string? author)
        {
            var caller = await CallerAsync().ConfigureAwait(false);
            if (caller == null)
            {
                return Forbid();
            }

            return _requests.Remove(caller.Value, title, author) ? NoContent() : BadRequest(BadTitle);
        }

        /// <summary>Puts a book on the caller's shelf. Idempotent: already shelved returns the existing entry.</summary>
        /// <param name="itemId">The book's item id.</param>
        /// <returns>200 the entry on the shelf; 400 a malformed item id.</returns>
        [HttpPut("{itemId}/Shelf")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<ShelfEntryResult>> Put([FromRoute] string itemId)
        {
            var caller = await CallerAsync().ConfigureAwait(false);
            if (caller == null)
            {
                return Forbid();
            }

            var result = _shelf.Add(caller.Value, itemId);
            return result.Outcome == ShelfAddOutcome.InvalidItem
                ? BadRequest(BadItemId)
                : ShelfEntryResult.From(result.Entry!);
        }

        /// <summary>Takes a book off the caller's shelf. Idempotent.</summary>
        /// <param name="itemId">The book's item id.</param>
        /// <returns>204; 400 a malformed item id.</returns>
        [HttpDelete("{itemId}/Shelf")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Delete([FromRoute] string itemId)
        {
            var caller = await CallerAsync().ConfigureAwait(false);
            if (caller == null)
            {
                return Forbid();
            }

            return _shelf.Remove(caller.Value, itemId) ? NoContent() : BadRequest(BadItemId);
        }

        /// <summary>Puts every listed book not yet shelved on the caller's shelf in one write (the client's one-time seed).</summary>
        /// <param name="body">The item ids.</param>
        /// <returns>200 the caller's whole shelf afterwards; 400 any malformed id, or more than <see cref="BookShelfService.MaxBatch"/> ids.</returns>
        [HttpPost("Shelf")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<BookShelfResult>> AddMany([FromBody] ShelfAddManyRequest body)
        {
            var caller = await CallerAsync().ConfigureAwait(false);
            if (caller == null)
            {
                return Forbid();
            }

            var result = _shelf.AddMany(caller.Value, body.ItemIds);
            return result.Outcome switch
            {
                ShelfAddManyOutcome.Saved => ToResult(result.Shelf, _requests.PendingFor(caller.Value)),
                ShelfAddManyOutcome.TooMany => BadRequest($"At most {BookShelfService.MaxBatch} ItemIds per request."),
                _ => BadRequest("Every ItemId must be a Jellyfin item id."),
            };
        }

        private static BookShelfResult ToResult(ShelfEntry[] shelf, ShelfRequest[] pending) =>
            new() { Books = shelf.Select(ShelfEntryResult.From).ToArray(), Pending = pending.Select(PendingRequestResult.From).ToArray() };

        private async Task<Guid?> CallerAsync()
        {
            var info = await _authContext.GetAuthorizationInfo(Request).ConfigureAwait(false);
            return CallerScope.Resolve(info.UserId, Guid.Empty);
        }
    }
}
