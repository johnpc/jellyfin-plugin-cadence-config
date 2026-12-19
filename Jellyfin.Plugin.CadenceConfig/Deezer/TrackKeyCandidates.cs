using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Jellyfin.Plugin.CadenceConfig.Deezer
{
    /// <summary>
    /// Generates the ordered list of <see cref="TrackKey"/>s a track can be looked up under. The first
    /// key is always the exact (artist, title) pair that <see cref="TrackKey"/> alone produced, so
    /// anything that matched before still matches first; the rest are looser fallbacks that close the
    /// gaps seen in real Deezer editorial playlists: a credited band name the library files under the
    /// front person ("Bob Seger &amp; The Silver Bullet Band" vs "Bob Seger"), a soundtrack or film tag
    /// in parentheses that is not a version marker ("(From “Grease”)", "(Spider-Man: Into the
    /// Spider-Verse)"), a multi-artist credit the library splits ("Axwell /\ Ingrosso" vs "Axwell"),
    /// and Deezer's own <c>title_short</c>. Pure, so every rule is unit-tested.
    /// </summary>
    public static class TrackKeyCandidates
    {
        private static readonly Regex ArtistSplit = new(
            @"\s*(?:,|&|/\\|\+|\b(?:and|feat\.?|featuring|ft\.?|vs\.?|with|x)\b)\s*",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

        private static readonly Regex TrailingParenthetical = new(
            @"\s*[\(\[][^)\]]*[\)\]]\s*$",
            RegexOptions.CultureInvariant | RegexOptions.Compiled);

        /// <summary>
        /// Keys to try, in order, for a Deezer track: exact first, then each looser artist/title
        /// variant. Distinct and valid only.
        /// </summary>
        /// <param name="track">The Deezer track.</param>
        /// <returns>Ordered candidate keys (possibly empty when the track has no usable artist/title).</returns>
        public static IReadOnlyList<TrackKey> ForDeezerTrack(DeezerTrack track)
        {
            return Combine(
                ArtistVariants(track.Artist?.Name),
                TitleVariants(track.Title, track.TitleShort));
        }

        /// <summary>
        /// Keys a library item should be indexed under: exact (first artist, title) first, then the
        /// same looser variants across every credited artist and album artist.
        /// </summary>
        /// <param name="artists">The item's track artists (may be empty).</param>
        /// <param name="albumArtists">The item's album artists (may be empty).</param>
        /// <param name="title">The item's title.</param>
        /// <returns>Ordered candidate keys (possibly empty).</returns>
        public static IReadOnlyList<TrackKey> ForLibraryItem(
            IReadOnlyList<string> artists,
            IReadOnlyList<string> albumArtists,
            string? title)
        {
            var names = new List<string>();
            foreach (var name in artists.Concat(albumArtists))
            {
                if (!string.IsNullOrWhiteSpace(name) && !names.Contains(name, StringComparer.OrdinalIgnoreCase))
                {
                    names.Add(name);
                }
            }

            var artistVariants = names.SelectMany(ArtistVariants).ToList();
            return Combine(artistVariants, TitleVariants(title, null));
        }

        /// <summary>
        /// The artist as credited, then the primary (first-listed) artist when the credit names more
        /// than one act or a backing band.
        /// </summary>
        /// <param name="artist">The raw artist credit.</param>
        /// <returns>Ordered distinct artist strings (empty for a blank credit).</returns>
        public static IReadOnlyList<string> ArtistVariants(string? artist)
        {
            var result = new List<string>();
            if (string.IsNullOrWhiteSpace(artist))
            {
                return result;
            }

            result.Add(artist.Trim());
            var primary = ArtistSplit.Split(artist.Trim())
                .Select(p => p.Trim())
                .FirstOrDefault(p => p.Length > 0);
            if (primary != null && !string.Equals(primary, artist.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                result.Add(primary);
            }

            return result;
        }

        /// <summary>
        /// The title as given, then Deezer's short title, then the title with every trailing
        /// parenthetical removed (one at a time, so "(From X) (Live)" peels back to the bare title).
        /// </summary>
        /// <param name="title">The full title.</param>
        /// <param name="titleShort">Deezer's <c>title_short</c>, or null for a library item.</param>
        /// <returns>Ordered distinct title strings (empty for a blank title).</returns>
        public static IReadOnlyList<string> TitleVariants(string? title, string? titleShort)
        {
            var result = new List<string>();
            if (string.IsNullOrWhiteSpace(title))
            {
                return result;
            }

            AddDistinct(result, title);
            if (!string.IsNullOrWhiteSpace(titleShort))
            {
                AddDistinct(result, titleShort);
            }

            var peeled = title.Trim();
            while (true)
            {
                var next = TrailingParenthetical.Replace(peeled, string.Empty).Trim();
                if (next.Length == 0 || next == peeled)
                {
                    break;
                }

                AddDistinct(result, next);
                peeled = next;
            }

            return result;
        }

        private static void AddDistinct(List<string> list, string value)
        {
            var trimmed = value.Trim();
            if (!list.Contains(trimmed, StringComparer.OrdinalIgnoreCase))
            {
                list.Add(trimmed);
            }
        }

        private static List<TrackKey> Combine(IReadOnlyList<string> artists, IReadOnlyList<string> titles)
        {
            var keys = new List<TrackKey>();
            foreach (var title in titles)
            {
                foreach (var artist in artists)
                {
                    var key = new TrackKey(artist, title);
                    if (key.IsValid && !keys.Contains(key))
                    {
                        keys.Add(key);
                    }
                }
            }

            return keys;
        }
    }
}
