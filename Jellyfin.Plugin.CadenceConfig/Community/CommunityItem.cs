using System;
using System.Collections.Generic;
using System.Linq;

namespace Jellyfin.Plugin.CadenceConfig.Community
{
    /// <summary>
    /// One entry of the community feed, caller-agnostic: who is behind it is kept as user ids so the
    /// per-caller <c>Mine</c> can be stamped at read time without rebuilding the feed.
    /// </summary>
    /// <param name="Kind">What happened.</param>
    /// <param name="Book">The book.</param>
    /// <param name="UserIds">The readers behind the item (several for Finished/Reading, exactly one for Rated/Shelved).</param>
    /// <param name="UserName">The reader's name for Rated/Shelved; null for the counted kinds.</param>
    /// <param name="Rating">The stars for Rated; null otherwise.</param>
    /// <param name="At">The latest event behind the item.</param>
    public sealed record CommunityItem(
        CommunityKind Kind,
        CommunityBook Book,
        IReadOnlyCollection<Guid> UserIds,
        string? UserName,
        int? Rating,
        DateTimeOffset At)
    {
        /// <summary>Gets how many distinct readers are behind the item.</summary>
        public int Readers => UserIds.Count;

        /// <summary>Whether a caller is among the readers behind the item.</summary>
        /// <param name="caller">The caller.</param>
        /// <returns>True when the item is (partly) about the caller.</returns>
        public bool IsMine(Guid caller) => UserIds.Contains(caller);
    }
}
