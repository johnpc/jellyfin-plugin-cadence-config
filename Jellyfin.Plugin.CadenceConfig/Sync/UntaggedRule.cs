using System;

namespace Jellyfin.Plugin.CadenceConfig.Sync
{
    /// <summary>
    /// Spots a track Jellyfin indexed before its tags were written: no artist of any kind, added
    /// recently. Music Grabber tags a file a beat after it lands, and a real-time folder monitor
    /// can probe it in between — the row then stays "untitled, no artist" for good, because a
    /// routine scan does not re-read a file it already knows. Such a track never matches a Deezer
    /// title, so the playlist stays short while the file sits right there. Pure, so the rule is tested;
    /// <see cref="UntaggedRepair"/> queues the actual re-read.
    /// </summary>
    public static class UntaggedRule
    {
        /// <summary>How far back a track counts as "recent" (a seven-day window covers a sync cadence many times over).</summary>
        public static readonly TimeSpan Window = TimeSpan.FromDays(7);

        /// <summary>Whether a track looks half-indexed and worth a forced metadata re-read.</summary>
        /// <param name="artistCount">Track artists Jellyfin knows.</param>
        /// <param name="albumArtistCount">Album artists Jellyfin knows.</param>
        /// <param name="createdUtc">When Jellyfin first saw the file.</param>
        /// <param name="nowUtc">Now.</param>
        /// <returns>True when it has no artist at all and was added within <see cref="Window"/>.</returns>
        public static bool IsUntagged(int artistCount, int albumArtistCount, DateTime createdUtc, DateTime nowUtc) =>
            artistCount == 0 && albumArtistCount == 0 && nowUtc - createdUtc <= Window && createdUtc <= nowUtc;
    }
}
