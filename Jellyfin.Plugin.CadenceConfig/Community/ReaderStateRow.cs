using System;

namespace Jellyfin.Plugin.CadenceConfig.Community
{
    /// <summary>
    /// One (user, AudioBook part) pair as Jellyfin holds it: the part's grouping fields and that user's
    /// play state on it. Plumbing emits one row per enabled user per part; the pure feed decides what they mean.
    /// </summary>
    /// <param name="UserId">The Jellyfin user.</param>
    /// <param name="UserName">The user's display name (shown to other signed-in users of this server).</param>
    /// <param name="ItemId">The part's Jellyfin item id.</param>
    /// <param name="Album">The album tag (the book title when the book has parts), or null for a loose file.</param>
    /// <param name="Name">The item name.</param>
    /// <param name="IndexNumber">The part number, or null.</param>
    /// <param name="Author">The author field (first album artist, else first artist), or null.</param>
    /// <param name="Played">Whether this user has played the part to the end.</param>
    /// <param name="PositionTicks">This user's saved position in the part (0 when none).</param>
    /// <param name="LastPlayedDate">When this user last played the part, or null when never.</param>
    public sealed record ReaderStateRow(
        Guid UserId,
        string UserName,
        Guid ItemId,
        string? Album,
        string Name,
        int? IndexNumber,
        string? Author,
        bool Played,
        long PositionTicks,
        DateTimeOffset? LastPlayedDate);
}
