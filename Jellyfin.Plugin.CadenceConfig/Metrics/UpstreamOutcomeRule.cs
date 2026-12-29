using System;
using System.Net;

namespace Jellyfin.Plugin.CadenceConfig.Metrics
{
    /// <summary>Classifies a response or a failure into an <see cref="UpstreamOutcome"/>. Pure.</summary>
    public static class UpstreamOutcomeRule
    {
        /// <summary>From a status code: below 400 ok, 4xx client error, 5xx (and anything stranger) server error.</summary>
        /// <param name="status">The response status.</param>
        /// <returns>The outcome.</returns>
        public static UpstreamOutcome FromStatus(HttpStatusCode status)
        {
            var code = (int)status;
            if (code < 400)
            {
                return UpstreamOutcome.Ok;
            }

            return code < 500 ? UpstreamOutcome.ClientError : UpstreamOutcome.ServerError;
        }

        /// <summary>From the exception a send threw: cancellation (HttpClient's timeout surfaces as <see cref="System.Threading.Tasks.TaskCanceledException"/>) is a timeout; everything else is a network error.</summary>
        /// <param name="exception">The exception.</param>
        /// <returns>The outcome.</returns>
        public static UpstreamOutcome FromException(Exception exception) =>
            exception is OperationCanceledException ? UpstreamOutcome.Timeout : UpstreamOutcome.NetworkError;

        /// <summary>The label value for an outcome (<c>client_error</c>, …).</summary>
        /// <param name="outcome">The outcome.</param>
        /// <returns>The label.</returns>
        public static string Label(UpstreamOutcome outcome) => MetricLabels.Snake(outcome);
    }
}
