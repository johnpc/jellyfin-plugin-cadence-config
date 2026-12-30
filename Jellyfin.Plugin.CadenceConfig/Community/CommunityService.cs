using System;
using System.Collections.Generic;
using System.Linq;
using Jellyfin.Plugin.CadenceConfig.Discover;
using Jellyfin.Plugin.CadenceConfig.Metrics;
using Jellyfin.Plugin.CadenceConfig.Ratings;
using Jellyfin.Plugin.CadenceConfig.Shelf;

namespace Jellyfin.Plugin.CadenceConfig.Community
{
    /// <summary>
    /// Serves the community feed: built from Jellyfin's play state, the rating store and the shelf store
    /// (<see cref="CommunityFeed"/>), kept process-wide for <see cref="Ttl"/> like the other library
    /// snapshots, and stamped with <c>Mine</c> for each caller on read. Reads only — nothing here writes.
    /// </summary>
    public sealed class CommunityService
    {
        /// <summary>How long a built feed is reused.</summary>
        public static readonly TimeSpan Ttl = TimeSpan.FromMinutes(5);

        private readonly IReaderStates _states;
        private readonly IBookRatingRepository _ratings;
        private readonly IBookShelfRepository _shelf;
        private readonly IMetrics _metrics;
        private readonly SnapshotCache<IReadOnlyList<CommunityItem>> _feed;

        /// <summary>Initializes a new instance of the <see cref="CommunityService"/> class.</summary>
        /// <param name="states">Jellyfin's per-user play state on the audiobook library.</param>
        /// <param name="ratings">The persisted ratings.</param>
        /// <param name="shelf">The persisted shelf entries.</param>
        /// <param name="now">The clock (UTC).</param>
        /// <param name="metrics">Where the feed size is reported.</param>
        public CommunityService(IReaderStates states, IBookRatingRepository ratings, IBookShelfRepository shelf, Func<DateTimeOffset> now, IMetrics metrics)
        {
            _states = states;
            _ratings = ratings;
            _shelf = shelf;
            _metrics = metrics;
            _feed = new SnapshotCache<IReadOnlyList<CommunityItem>>(Build, Ttl, now);
        }

        /// <summary>The feed as one caller sees it (<c>Mine</c> marks the items they are behind).</summary>
        /// <param name="caller">The signed-in user.</param>
        /// <returns>The items, newest first.</returns>
        public CommunityResult ForCaller(Guid caller)
        {
            return new CommunityResult { Items = _feed.Get().Select(i => CommunityItemResult.From(i, caller)).ToList() };
        }

        private IReadOnlyList<CommunityItem> Build()
        {
            var items = CommunityFeed.Build(_states.Rows(), _ratings.Load(), _shelf.Load(), _states.UserNames());
            _metrics.SetGauge(CadenceMetrics.BookCommunityItems, items.Count);
            return items;
        }
    }
}
