using System;
using System.Collections.Generic;
using Jellyfin.Plugin.CadenceConfig.Deezer;

namespace Jellyfin.Plugin.CadenceConfig.Grab
{
    /// <summary>
    /// Turns Deezer tracks into Music Grabber bulk-import lines ("Artist - Title"). The bulk path is
    /// deliberate: a bulk/watched download must PROVE it is the requested artist and version
    /// (fingerprint, expected duration, source metadata; live/remix/cover variants skipped) before it
    /// is filed, whereas a hand-picked search result is trusted as-is — which is how a "Long Version"
    /// or an "Official Live Video" used to land in a playlist under the wrong name.
    /// </summary>
    public static class BulkImportLines
    {
        /// <summary>The grabber skips any line longer than this.</summary>
        private const int MaxLineLength = 200;

        /// <summary>
        /// One line per track, deduped (case-insensitive), blanks and over-long lines dropped. Dashes
        /// INSIDE an artist or title become spaces, because the grabber splits a line at its first
        /// dash — "Jay-Z - Song" would otherwise read as artist "Jay".
        /// </summary>
        /// <param name="tracks">The tracks to request.</param>
        /// <returns>The bulk-import lines.</returns>
        public static IReadOnlyList<string> Build(IEnumerable<DeezerTrack> tracks)
        {
            ArgumentNullException.ThrowIfNull(tracks);
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var lines = new List<string>();
            foreach (var t in tracks)
            {
                var artist = Undash(t.Artist?.Name);
                var title = Undash(t.Title);
                if (artist.Length == 0 || title.Length == 0)
                {
                    continue;
                }

                var line = $"{artist} - {title}";
                if (line.Length <= MaxLineLength && seen.Add(line))
                {
                    lines.Add(line);
                }
            }

            return lines;
        }

        private static string Undash(string? s) =>
            string.Join(' ', (s ?? string.Empty).Replace('-', ' ').Replace('\u2013', ' ').Replace('\u2014', ' ')
                .Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }
}
