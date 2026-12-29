using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading.Tasks;
using Jellyfin.Plugin.CadenceConfig.Shelf;
using MediaBrowser.Controller.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.CadenceConfig.Api
{
    /// <summary>
    /// <c>/Cadence/Books</c>: a signed-in user's own bookshelf — the audiobooks they chose to add.
    /// Caller-scoped — the user comes from the verified token and there is no userId parameter, so
    /// nobody can read or write another user's shelf. Thin plumbing over <see cref="BookShelfService"/>.
    /// </summary>
    [ApiController]
    [Authorize]
    [Route("Cadence/Books")]
    [ExcludeFromCodeCoverage]
    public class BookShelfController : ControllerBase
    {
        private const string BadItemId = "itemId must be a Jellyfin item id.";
        private readonly IAuthorizationContext _authContext;
        private readonly BookShelfService _shelf;

        /// <summary>Initializes a new instance of the <see cref="BookShelfController"/> class.</summary>
        /// <param name="authContext">Resolves the caller from the request's token.</param>
        /// <param name="shelf">The shelf service.</param>
        public BookShelfController(IAuthorizationContext authContext, BookShelfService shelf)
        {
            _authContext = authContext;
            _shelf = shelf;
        }

        /// <summary>Everything on the caller's shelf, most recently added first.</summary>
        /// <returns>The caller's shelf.</returns>
        [HttpGet("Shelf")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<ActionResult<BookShelfResult>> List()
        {
            var caller = await CallerAsync().ConfigureAwait(false);
            if (caller == null)
            {
                return Forbid();
            }

            return ToResult(_shelf.ListFor(caller.Value));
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
                ShelfAddManyOutcome.Saved => ToResult(result.Shelf),
                ShelfAddManyOutcome.TooMany => BadRequest($"At most {BookShelfService.MaxBatch} ItemIds per request."),
                _ => BadRequest("Every ItemId must be a Jellyfin item id."),
            };
        }

        private static BookShelfResult ToResult(ShelfEntry[] shelf) =>
            new() { Books = shelf.Select(ShelfEntryResult.From).ToArray() };

        private async Task<Guid?> CallerAsync()
        {
            var info = await _authContext.GetAuthorizationInfo(Request).ConfigureAwait(false);
            return CallerScope.Resolve(info.UserId, Guid.Empty);
        }
    }
}
