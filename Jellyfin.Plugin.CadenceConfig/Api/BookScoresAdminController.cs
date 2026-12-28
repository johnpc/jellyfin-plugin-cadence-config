using System.Diagnostics.CodeAnalysis;
using Jellyfin.Plugin.CadenceConfig.Scores;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.CadenceConfig.Api
{
    /// <summary>
    /// The dashboard's side of book scores: see how the cache stands (and which titles nobody could
    /// match) and start a refresh now. Jellyfin administrators only. Never returns the Hardcover token.
    /// </summary>
    [ApiController]
    [Authorize(Policy = "RequiresElevation")]
    [Route("Cadence/Books/Scores")]
    [ExcludeFromCodeCoverage]
    public class BookScoresAdminController : ControllerBase
    {
        private readonly BookScoreStore _store;
        private readonly ScoreRefreshService _service;

        /// <summary>Initializes a new instance of the <see cref="BookScoresAdminController"/> class.</summary>
        /// <param name="store">The score cache.</param>
        /// <param name="service">The refresh engine.</param>
        public BookScoresAdminController(BookScoreStore store, ScoreRefreshService service)
        {
            _store = store;
            _service = service;
        }

        /// <summary>The state of the cache: last run, counts, unmatched and errored titles.</summary>
        /// <returns>The status.</returns>
        [HttpGet("Status")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public ActionResult<ScoreStatusResult> Status()
        {
            var config = Plugin.GetConfiguration();
            return ScoreStatusResult.From(_store.All(), _store.LastRun, _service.Running, !string.IsNullOrWhiteSpace(config.HardcoverApiToken));
        }

        /// <summary>Starts a refresh in the background.</summary>
        /// <returns>202 started · 409 already running · 404 feature off.</returns>
        [HttpPost("Refresh")]
        [ProducesResponseType(StatusCodes.Status202Accepted)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public IActionResult Refresh()
        {
            if (!Plugin.GetConfiguration().BookScoresEnabled)
            {
                return NotFound();
            }

            return _service.StartInBackground() ? Accepted() : Conflict();
        }
    }
}
