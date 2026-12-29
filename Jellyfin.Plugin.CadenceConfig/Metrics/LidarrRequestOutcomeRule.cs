namespace Jellyfin.Plugin.CadenceConfig.Metrics
{
    /// <summary>Classifies a proxied Lidarr write for <c>cadence_lidarr_requests_total</c>. Pure.</summary>
    public static class LidarrRequestOutcomeRule
    {
        /// <summary>From Lidarr's status code: below 400 ok, else error.</summary>
        /// <param name="statusCode">The status Lidarr answered.</param>
        /// <returns>The outcome.</returns>
        public static LidarrRequestOutcome FromStatus(int statusCode) =>
            statusCode < 400 ? LidarrRequestOutcome.Ok : LidarrRequestOutcome.Error;

        /// <summary>Counts one proxied write.</summary>
        /// <param name="metrics">Where to record.</param>
        /// <param name="outcome">How it ended.</param>
        public static void Record(IMetrics metrics, LidarrRequestOutcome outcome)
        {
            System.ArgumentNullException.ThrowIfNull(metrics);
            metrics.Increment(CadenceMetrics.LidarrRequests, MetricLabels.Lower(outcome));
        }
    }
}
