namespace Jellyfin.Plugin.CadenceConfig.Metrics
{
    /// <summary>How a write proxied to Lidarr ended — the <c>outcome</c> label of <c>cadence_lidarr_requests_total</c>.</summary>
    public enum LidarrRequestOutcome
    {
        /// <summary>Lidarr accepted it (2xx/3xx).</summary>
        Ok,

        /// <summary>The proxy refused it before Lidarr saw it: not allowlisted, or Lidarr not configured.</summary>
        Rejected,

        /// <summary>Lidarr answered 4xx/5xx or could not be reached.</summary>
        Error,
    }
}
