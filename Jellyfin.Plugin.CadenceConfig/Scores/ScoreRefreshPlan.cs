using System;

namespace Jellyfin.Plugin.CadenceConfig.Scores
{
    /// <summary>
    /// Decides which books a refresh run re-asks the providers about, so a daily run stays cheap: a match is
    /// trusted for a week, a miss is retried after a day (catalogues grow), an error after an hour — and a miss
    /// or error made by an older <see cref="ScoreMatcher.Version"/> is redone at once, so new matching rules
    /// reach the library on the first refresh after a plugin update.
    /// </summary>
    public static class ScoreRefreshPlan
    {
        /// <summary>How long a confident match is kept before re-reading the rating.</summary>
        public static readonly TimeSpan MatchTtl = TimeSpan.FromDays(7);

        /// <summary>How long before an unmatched book is searched again.</summary>
        public static readonly TimeSpan MissTtl = TimeSpan.FromDays(1);

        /// <summary>How long before a book whose lookup errored is tried again.</summary>
        public static readonly TimeSpan ErrorTtl = TimeSpan.FromHours(1);

        /// <summary>Whether the stored verdict is stale enough to redo — or was made from a different title/author than the book
        /// carries now (the owner fixed its tags: a retitled book may be a different work, so even a match is redone).</summary>
        /// <param name="existing">The stored verdict, or null when the book was never looked up.</param>
        /// <param name="now">The current time.</param>
        /// <param name="currentTitle">The book's title in the library right now.</param>
        /// <param name="currentAuthor">The book's author field right now, or empty.</param>
        /// <returns>True to query the providers again.</returns>
        public static bool ShouldRefresh(BookScore? existing, DateTimeOffset now, string currentTitle, string currentAuthor)
        {
            if (existing != null && (TitleNormalizer.Normalize(existing.Title) != TitleNormalizer.Normalize(currentTitle)
                || TitleNormalizer.Normalize(existing.Author) != TitleNormalizer.Normalize(currentAuthor)))
            {
                return true;
            }

            return ShouldRefresh(existing, now);
        }

        /// <summary>Whether the stored verdict is stale enough to redo, by age and matcher version alone.</summary>
        /// <param name="existing">The stored verdict, or null when the book was never looked up.</param>
        /// <param name="now">The current time.</param>
        /// <returns>True to query the providers again.</returns>
        public static bool ShouldRefresh(BookScore? existing, DateTimeOffset now)
        {
            if (existing == null)
            {
                return true;
            }

            if (existing.State != MatchState.Matched && existing.MatcherVersion < ScoreMatcher.Version)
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
