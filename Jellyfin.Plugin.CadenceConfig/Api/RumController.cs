using System.Diagnostics.CodeAnalysis;
using Jellyfin.Plugin.CadenceConfig.Metrics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.CadenceConfig.Api
{
    /// <summary>
    /// <c>POST /Cadence/Rum</c>: a signed-in Cadence client reports what it did (app launched, play started,
    /// search…) as counts, batched. Names are allowlisted server-side (<see cref="RumEventAllowlist"/>) and
    /// nothing else is kept — no ids, no titles, no user. 404 unless metrics are enabled; the client learns
    /// that from <c>Telemetry</c> in <c>GET /Cadence/Config</c>. Thin plumbing over <see cref="RumIngest"/>.
    /// </summary>
    [ApiController]
    [Authorize]
    [Route("Cadence")]
    [ExcludeFromCodeCoverage]
    public class RumController : ControllerBase
    {
        private readonly IMetrics _metrics;

        /// <summary>Initializes a new instance of the <see cref="RumController"/> class.</summary>
        /// <param name="metrics">The registry (or the no-op when the gate is off).</param>
        public RumController(IMetrics metrics)
        {
            _metrics = metrics;
        }

        /// <summary>Counts a batch of client events.</summary>
        /// <param name="body">The events.</param>
        /// <returns>204 counted · 400 more than 50 events · 404 metrics disabled.</returns>
        [HttpPost("Rum")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public IActionResult Post([FromBody] RumRequest? body)
        {
            if (!_metrics.Enabled)
            {
                return NotFound();
            }

            if (RumIngest.Verdict(body) == RumBatchVerdict.TooLarge)
            {
                return BadRequest($"At most {RumIngest.MaxEvents} events per batch.");
            }

            RumIngest.Record(_metrics, body);
            return NoContent();
        }
    }
}
