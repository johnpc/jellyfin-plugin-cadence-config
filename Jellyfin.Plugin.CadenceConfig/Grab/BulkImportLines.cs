using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Jellyfin.Plugin.CadenceConfig.Deezer;

namespace Jellyfin.Plugin.CadenceConfig.Grab
{
    /// <summary>
    /// Turns playlist tracks into Music Grabber bulk-import lines ("Artist - Title"). The bulk path is
    /// used because it verifies each download against the requested artist, where a per-track pick would not.
    /// The grabber tags files with the names on the line, so they are sent exactly as the service has them.
    /// </summary>
    public static class BulkImportLines
    {
        private const int MaxLineLength = 200;

        // The grabber splits a line at its first dash with spaces around it. "Jay-Z" is safe; only an artist
        // that contains such a dash itself has to lose it.
        private static readonly Regex SpacedDash = new(
            @"\s+[-\u2013\u2014]\s+",
            RegexOptions.CultureInvariant | RegexOptions.Compiled);

        private static readonly Regex Whitespace = new(@"\s+", RegexOptions.CultureInvariant | RegexOptions.Compiled);

        /// <summary>Builds the lines, in order, each with its track; repeats and unusable tracks are left out.</summary>
        /// <param name="tracks">The tracks to request.</param>
        /// <returns>The tracks by line.</returns>
        public static IReadOnlyDictionary<string, DeezerTrack> Build(IEnumerable<DeezerTrack> tracks)
        {
            ArgumentNullException.ThrowIfNull(tracks);
            var lines = new Dictionary<string, DeezerTrack>(StringComparer.OrdinalIgnoreCase);
            foreach (var track in tracks)
            {
                var artist = SpacedDash.Replace(Clean(track.Artist?.Name), " ");
                var title = Clean(track.Title);
                var line = $"{artist} - {title}";
                if (artist.Length > 0 && title.Length > 0 && line.Length <= MaxLineLength)
                {
                    lines.TryAdd(line, track);
                }
            }

            return lines;
        }

        private static string Clean(string? value) => Whitespace.Replace(value ?? string.Empty, " ").Trim();
    }
}
