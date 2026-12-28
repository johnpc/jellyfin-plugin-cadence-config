using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading.Tasks;
using Jellyfin.Plugin.CadenceConfig.Ratings;
using MediaBrowser.Controller.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.CadenceConfig.Api
{
    /// <summary>
    /// <c>/Cadence/Books</c>: a signed-in user's own star ratings of audiobooks. Caller-scoped — the
    /// user comes from the verified token and there is no userId parameter, so nobody can read or
    /// write another user's ratings. Thin plumbing over <see cref="BookRatingsService"/>.
    /// </summary>
    [ApiController]
    [Authorize]
    [Route("Cadence/Books")]
    [ExcludeFromCodeCoverage]
    public class BookRatingsController : ControllerBase
    {
        private readonly IAuthorizationContext _authContext;
        private readonly BookRatingsService _ratings;

        /// <summary>Initializes a new instance of the <see cref="BookRatingsController"/> class.</summary>
        /// <param name="authContext">Resolves the caller from the request's token.</param>
        /// <param name="ratings">The ratings service.</param>
        public BookRatingsController(IAuthorizationContext authContext, BookRatingsService ratings)
        {
            _authContext = authContext;
            _ratings = ratings;
        }

        /// <summary>Everything the caller has rated.</summary>
        /// <returns>The caller's ratings.</returns>
        [HttpGet("Ratings")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<ActionResult<BookRatingsResult>> List()
        {
            var caller = await CallerAsync().ConfigureAwait(false);
            if (caller == null)
            {
                return Forbid();
            }

            return new BookRatingsResult { Ratings = _ratings.ListFor(caller.Value).Select(BookRatingResult.From).ToArray() };
        }

        /// <summary>Sets the caller's rating of a book.</summary>
        /// <param name="itemId">The book's item id.</param>
        /// <param name="body">The stars.</param>
        /// <returns>200 the stored rating; 400 a rating outside 1–5 or a malformed item id.</returns>
        [HttpPut("{itemId}/Rating")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<BookRatingResult>> Put([FromRoute] string itemId, [FromBody] BookRatingRequest body)
        {
            var caller = await CallerAsync().ConfigureAwait(false);
            if (caller == null)
            {
                return Forbid();
            }

            var result = _ratings.Rate(caller.Value, itemId, body.Rating);
            return result.Outcome switch
            {
                RateOutcome.Saved => BookRatingResult.From(result.Rating!),
                RateOutcome.InvalidRating => BadRequest($"Rating must be a whole number from {BookRatingStore.MinRating} to {BookRatingStore.MaxRating}."),
                _ => BadRequest("itemId must be a Jellyfin item id."),
            };
        }

        /// <summary>Clears the caller's rating of a book. Idempotent.</summary>
        /// <param name="itemId">The book's item id.</param>
        /// <returns>204; 400 a malformed item id.</returns>
        [HttpDelete("{itemId}/Rating")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Delete([FromRoute] string itemId)
        {
            var caller = await CallerAsync().ConfigureAwait(false);
            if (caller == null)
            {
                return Forbid();
            }

            return _ratings.Clear(caller.Value, itemId) ? NoContent() : BadRequest("itemId must be a Jellyfin item id.");
        }

        private async Task<Guid?> CallerAsync()
        {
            var info = await _authContext.GetAuthorizationInfo(Request).ConfigureAwait(false);
            return CallerScope.Resolve(info.UserId, Guid.Empty);
        }
    }
}
