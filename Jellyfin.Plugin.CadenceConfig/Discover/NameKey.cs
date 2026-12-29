using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Jellyfin.Plugin.CadenceConfig.Discover
{
    /// <summary>
    /// The key two artist or album names are compared under: case-folded, accents removed, whitespace
    /// collapsed. "Beyoncé" is "beyonce", "The  Weeknd " is "the weeknd". Deliberately NOT the
    /// aggressive <see cref="Deezer.TrackKey"/> normalization — a name here is a whole entity, so
    /// punctuation and "feat." credits must still tell two artists apart.
    /// </summary>
    public static class NameKey
    {
        private static readonly Regex Whitespace = new(@"\s+", RegexOptions.CultureInvariant | RegexOptions.Compiled);

        /// <summary>The comparison key of a name (empty for a blank name).</summary>
        /// <param name="name">The name as written.</param>
        /// <returns>The folded key.</returns>
        public static string Of(string? name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return string.Empty;
            }

            var decomposed = name.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(decomposed.Length);
            foreach (var ch in decomposed)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                {
                    sb.Append(ch);
                }
            }

            return Whitespace.Replace(sb.ToString().Normalize(NormalizationForm.FormC), " ");
        }

        /// <summary>Whether two names are the same entity under the key (blank never matches).</summary>
        /// <param name="left">One name.</param>
        /// <param name="right">The other.</param>
        /// <returns>True when both fold to the same non-empty key.</returns>
        public static bool Same(string? left, string? right)
        {
            var l = Of(left);
            return l.Length > 0 && l == Of(right);
        }
    }
}
