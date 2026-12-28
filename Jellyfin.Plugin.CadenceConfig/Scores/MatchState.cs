namespace Jellyfin.Plugin.CadenceConfig.Scores
{
    /// <summary>What the last refresh concluded about one book. Exactly one state; never a cluster of flags.</summary>
    public enum MatchState
    {
        /// <summary>A provider returned a confident match with at least one rating.</summary>
        Matched,

        /// <summary>Every provider was asked and none had a confident match (or the match had no ratings).</summary>
        Unmatched,

        /// <summary>A provider failed (network, rate limit, bad response) before a verdict was reached; retried sooner than a miss.</summary>
        Error,
    }
}
