using System;

namespace Jellyfin.Plugin.CadenceConfig.Scores
{
    /// <summary>
    /// Decides which books a refresh run re-asks the providers about, so a daily run stays cheap: a match is
    /// trusted for a week, a miss is retried after a day (catalogues grow), an error after an hour.
    /// </summary>
    public static class ScoreRefreshPlan
    {
        /// <summary>How long a confident match is kept before re-reading the rating.</summary>
        public static readonly TimeSpan MatchTtl = TimeSpan.FromDays(7);

        /// <summary>How long before an unmatched book is searched again.</summary>
        public static readonly TimeSpan MissTtl = TimeSpan.FromDays(1);

        /// <summary>How long before a book whose lookup errored is tried again.</summary>
        public static readonly TimeSpan ErrorTtl = TimeSpan.FromHours(1);

        /// <summary>Whether the stored verdict is stale enough to redo.</summary>
        /// <param name="existing">The stored verdict, or null when the book was never looked up.</param>
        /// <param name="now">The current time.</param>
        /// <returns>True to query the providers again.</returns>
        public static bool ShouldRefresh(BookScore? existing, DateTimeOffset now)
        {
            if (existing == null)
            {
                return true;
            }

            var ttl = existing.State switch
            {
                MatchState.Matched => MatchTtl,
                MatchState.Unmatched => MissTtl,
                _ => ErrorTtl,
            };
            return existing.FetchedAt + ttl <= now;
        }
    }
}
