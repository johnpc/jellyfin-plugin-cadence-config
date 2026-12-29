using System.Collections.Generic;
using Jellyfin.Plugin.CadenceConfig.Deezer;

namespace Jellyfin.Plugin.CadenceConfig.Discover
{
    /// <summary>
    /// Measures how much of a Deezer playlist Cadence already has, track by track, against the
    /// library's <see cref="TrackKey"/> index — the same resolution the import uses, so the number a
    /// user sees before following is the number of songs the follow will add. Pure.
    /// </summary>
    public static class PlaylistCoverageBuilder
    {
        /// <summary>How many missing artists are listed at most.</summary>
        public const int MaxMissingArtists = 50;

        /// <summary>How many tracks are listed at most.</summary>
        public const int MaxTracks = 100;

        /// <summary>Builds the coverage.</summary>
        /// <param name="deezerId">Deezer's playlist id.</param>
        /// <param name="tracks">The playlist's tracks in order.</param>
        /// <param name="libraryByKey">The library's TrackKey → item id index.</param>
        /// <returns>The coverage.</returns>
        public static PlaylistCoverage Build(string deezerId, IReadOnlyList<DeezerTrack> tracks, IReadOnlyDictionary<TrackKey, string> libraryByKey)
        {
            var onCadence = 0;
            var missingArtists = new List<string>();
            var seenMissing = new HashSet<string>();
            var listed = new List<CoverageTrack>();

            foreach (var track in tracks)
            {
                var itemId = DeezerMatcher.Resolve(track, libraryByKey);
                var artist = track.Artist?.Name?.Trim() ?? string.Empty;
                if (itemId != null)
                {
                    onCadence++;
                }
                else if (artist.Length > 0 && missingArtists.Count < MaxMissingArtists && seenMissing.Add(NameKey.Of(artist)))
                {
                    missingArtists.Add(artist);
                }

                if (listed.Count < MaxTracks)
                {
                    listed.Add(new CoverageTrack
                    {
                        Title = track.Title ?? string.Empty,
                        Artist = artist,
                        Album = track.Album?.Title,
                        Availability = itemId != null ? Availability.OnCadence : Availability.NotOnCadence,
                        ItemId = itemId,
                    });
                }
            }

            return new PlaylistCoverage
            {
                DeezerId = deezerId,
                Total = tracks.Count,
                OnCadence = onCadence,
                MissingArtists = missingArtists,
                Tracks = listed,
            };
        }

        /// <summary>The coverage of a playlist Deezer would not give us: nothing known.</summary>
        /// <param name="deezerId">Deezer's playlist id.</param>
        /// <returns>An empty coverage.</returns>
        public static PlaylistCoverage Unknown(string deezerId) => new() { DeezerId = deezerId };
    }
}
