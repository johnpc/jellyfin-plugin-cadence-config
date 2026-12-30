using System;
using System.Collections.Generic;

namespace Jellyfin.Plugin.CadenceConfig.Community
{
    /// <summary>
    /// What the community feed reads from Jellyfin: every enabled user's play state on every AudioBook
    /// part, and who those users are. Plumbing implements it; <see cref="CommunityFeed"/> decides with it.
    /// </summary>
    public interface IReaderStates
    {
        /// <summary>One row per enabled user per AudioBook item, untouched parts included (the feed needs the whole book to call it finished).</summary>
        /// <returns>The rows, any order.</returns>
        IReadOnlyList<ReaderStateRow> Rows();

        /// <summary>Every enabled user by id (disabled accounts are left out of the feed entirely).</summary>
        /// <returns>User id → display name.</returns>
        IReadOnlyDictionary<Guid, string> UserNames();
    }
}
