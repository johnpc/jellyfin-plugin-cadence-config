using System.Diagnostics.CodeAnalysis;
using Jellyfin.Plugin.CadenceConfig.Scores;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.CadenceConfig.Api
{
    /// <summary>
    /// <c>GET /Cadence/Books/Scores</c>: every scored audiobook, one entry per part, for the Cadence client's
    /// Books list. Aggregate catalogue data (nothing per user), so any signed-in user may read it.
    /// </summary>
    [ApiController]
    [Authorize]
    [Route("Cadence/Books/Scores")]
    [ExcludeFromCodeCoverage]
    public class BookScoresController : ControllerBase
    {
        private readonly BookScoreStore _store;

        /// <summary>Initializes a new instance of the <see cref="BookScoresController"/> class.</summary>
        /// <param name="store">The score cache.</param>
        public BookScoresController(BookScoreStore store)
        {
            _store = store;
        }

        /// <summary>Every matched book's score, keyed by each of its part item ids.</summary>
        /// <returns>The scores; 404 when the feature is turned off.</returns>
        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public ActionResult<BookScoresResult> Get()
        {
            if (!Plugin.GetConfiguration().BookScoresEnabled)
            {
                return NotFound();
            }

            return BookScoresResult.From(_store.All(), _store.LastRun);
        }
    }
}
