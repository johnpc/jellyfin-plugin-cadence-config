using System;
using System.Collections.Generic;
using System.Linq;
using Jellyfin.Plugin.CadenceConfig.Deezer;

namespace Jellyfin.Plugin.CadenceConfig.Sync
{
    /// <summary>Which of a playlist's tracks a subscription has not seen before (by Deezer track id).</summary>
    public static class NewTracks
    {
        /// <summary>The tracks whose id is not in <paramref name="knownIds"/>. A track without an id (0) always counts as new.</summary>
        /// <param name="knownIds">Ids seen on earlier runs.</param>
        /// <param name="tracks">The playlist's current tracks.</param>
        /// <returns>The unseen tracks, in playlist order.</returns>
        public static IReadOnlyList<DeezerTrack> Since(IReadOnlyCollection<long> knownIds, IEnumerable<DeezerTrack> tracks)
        {
            ArgumentNullException.ThrowIfNull(knownIds);
            ArgumentNullException.ThrowIfNull(tracks);
            var known = new HashSet<long>(knownIds);
            return tracks.Where(t => t.Id == 0 || !known.Contains(t.Id)).ToList();
        }

        /// <summary>Every id on the playlist, for storing as the next run's known set.</summary>
        /// <param name="tracks">The playlist's current tracks.</param>
        /// <returns>The non-zero ids.</returns>
        public static IReadOnlyList<long> Ids(IEnumerable<DeezerTrack> tracks)
        {
            ArgumentNullException.ThrowIfNull(tracks);
            return tracks.Select(t => t.Id).Where(id => id != 0).Distinct().ToList();
        }
    }
}
