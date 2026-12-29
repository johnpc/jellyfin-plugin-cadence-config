using System;
using System.Collections.Generic;
using System.Linq;

namespace Jellyfin.Plugin.CadenceConfig.Discover
{
    /// <summary>
    /// Which of a caller's favorite artists New Releases scans: distinct names, alphabetical, the
    /// first <see cref="Cap"/> — a bound on Deezer calls that is the same every time for the same
    /// favorites, so the cached answer is stable. Pure.
    /// </summary>
    public static class FavoriteArtistPicker
    {
        /// <summary>How many favorite artists are scanned at most.</summary>
        public const int Cap = 40;

        /// <summary>Picks the artists to scan.</summary>
        /// <param name="favoriteNames">The caller's favorite artist names, any order, duplicates tolerated.</param>
        /// <returns>At most <see cref="Cap"/> distinct names, alphabetical.</returns>
        public static IReadOnlyList<string> Pick(IEnumerable<string?> favoriteNames)
        {
            return favoriteNames
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Select(n => n!.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                .Take(Cap)
                .ToList();
        }
    }
}
