using System;
using System.Diagnostics;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.CadenceConfig.Configuration;

namespace Jellyfin.Plugin.CadenceConfig.Metrics
{
    /// <summary>
    /// The ONE place every outbound call is counted: a <see cref="DelegatingHandler"/> on the named
    /// "CadenceConfig" HTTP client that records <c>cadence_upstream_requests_total</c> and
    /// <c>cadence_upstream_request_duration_seconds</c> for each request, classified by host
    /// (<see cref="UpstreamClassifier"/>) and result (<see cref="UpstreamOutcomeRule"/>). Failures are
    /// recorded and rethrown unchanged, so callers behave exactly as before.
    /// </summary>
    public sealed class UpstreamMetricsHandler : DelegatingHandler
    {
        private readonly IMetrics _metrics;
        private readonly Func<PluginConfiguration> _config;

        /// <summary>Initializes a new instance of the <see cref="UpstreamMetricsHandler"/> class.</summary>
        /// <param name="metrics">Where to record.</param>
        /// <param name="config">Reads the current plugin configuration (the self-hosted URLs).</param>
        public UpstreamMetricsHandler(IMetrics metrics, Func<PluginConfiguration> config)
        {
            _metrics = metrics;
            _config = config;
        }

        /// <inheritdoc />
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);
            var dependency = UpstreamClassifier.Label(UpstreamClassifier.Classify(request.RequestUri, _config()));
            var started = Stopwatch.GetTimestamp();
            try
            {
                var response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
                Record(dependency, UpstreamOutcomeRule.FromStatus(response.StatusCode), started);
                return response;
            }
            catch (Exception ex)
            {
                Record(dependency, UpstreamOutcomeRule.FromException(ex), started);
                throw;
            }
        }

        private void Record(string dependency, UpstreamOutcome outcome, long started)
        {
            _metrics.Increment(CadenceMetrics.UpstreamRequests, dependency, UpstreamOutcomeRule.Label(outcome));
            _metrics.Observe(CadenceMetrics.UpstreamRequestDuration, Stopwatch.GetElapsedTime(started).TotalSeconds, dependency);
        }
    }
}
