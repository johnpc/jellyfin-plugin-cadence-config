using System;
using System.Collections.Generic;

namespace Jellyfin.Plugin.CadenceConfig.Discover
{
    /// <summary>
    /// Lidarr's tracked artists keyed for lookup, or the knowledge that Lidarr could not be asked.
    /// Answers <see cref="LidarrTracking"/> per name so the availability rule never sees a bare bool.
    /// </summary>
    public sealed class LidarrArtistIndex
    {
        /// <summary>The index when Lidarr is not configured or did not answer.</summary>
        public static readonly LidarrArtistIndex Unavailable = new(null);

        private readonly HashSet<string>? _keys;

        private LidarrArtistIndex(IEnumerable<string>? names)
        {
            if (names == null)
            {
                return;
            }

            _keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var name in names)
            {
                var key = NameKey.Of(name);
                if (key.Length > 0)
                {
                    _keys.Add(key);
                }
            }
        }

        /// <summary>Builds the index from Lidarr's answer; null (no answer) gives <see cref="Unavailable"/>.</summary>
        /// <param name="trackedNames">The tracked artist names, or null.</param>
        /// <returns>The index.</returns>
        public static LidarrArtistIndex From(IReadOnlyList<string>? trackedNames) =>
            trackedNames == null ? Unavailable : new LidarrArtistIndex(trackedNames);

        /// <summary>What Lidarr says about an artist.</summary>
        /// <param name="name">The artist name.</param>
        /// <returns>The tracking state.</returns>
        public LidarrTracking Tracking(string? name)
        {
            if (_keys == null)
            {
                return LidarrTracking.Unavailable;
            }

            var key = NameKey.Of(name);
            return key.Length > 0 && _keys.Contains(key) ? LidarrTracking.Tracked : LidarrTracking.NotTracked;
        }
    }
}
