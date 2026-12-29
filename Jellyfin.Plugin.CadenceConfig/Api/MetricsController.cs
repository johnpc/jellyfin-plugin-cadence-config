using System.Diagnostics.CodeAnalysis;
using Jellyfin.Plugin.CadenceConfig.Metrics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.CadenceConfig.Api
{
    /// <summary>
    /// <c>GET /Cadence/Metrics</c>: the Prometheus scrape endpoint. Jellyfin administrators only (an admin
    /// API key qualifies, which is what Prometheus uses). 404 unless the process has
    /// <c>CADENCE_METRICS_ENABLED=true</c>, so a server that never opted in shows nothing. Thin plumbing over
    /// <see cref="IMetrics.Render"/>.
    /// </summary>
    [ApiController]
    [Authorize(Policy = "RequiresElevation")]
    [Route("Cadence")]
    [ExcludeFromCodeCoverage]
    public class MetricsController : ControllerBase
    {
        private readonly IMetrics _metrics;

        /// <summary>Initializes a new instance of the <see cref="MetricsController"/> class.</summary>
        /// <param name="metrics">The registry (or the no-op when the gate is off).</param>
        public MetricsController(IMetrics metrics)
        {
            _metrics = metrics;
        }

        /// <summary>Everything collected, as Prometheus text exposition 0.0.4.</summary>
        /// <returns>200 text/plain; 404 when metrics are disabled.</returns>
        [HttpGet("Metrics")]
        [Produces("text/plain")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public IActionResult Get()
        {
            if (!_metrics.Enabled)
            {
                return NotFound();
            }

            return Content(_metrics.Render(), PrometheusText.ContentType);
        }
    }
}
