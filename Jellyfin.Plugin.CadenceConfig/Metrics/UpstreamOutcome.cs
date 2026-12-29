namespace Jellyfin.Plugin.CadenceConfig.Metrics
{
    /// <summary>How an outbound HTTP call ended — the <c>outcome</c> label, snake_cased.</summary>
    public enum UpstreamOutcome
    {
        /// <summary>A 2xx or 3xx response.</summary>
        Ok,

        /// <summary>A 4xx response.</summary>
        ClientError,

        /// <summary>A 5xx response.</summary>
        ServerError,

        /// <summary>The call was cancelled before a response (the client's timeout, or the caller gave up).</summary>
        Timeout,

        /// <summary>No response at all: DNS, connection refused, TLS, a dropped socket.</summary>
        NetworkError,
    }
}
