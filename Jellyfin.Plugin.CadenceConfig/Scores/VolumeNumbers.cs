using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Jellyfin.Plugin.CadenceConfig.Scores
{
    /// <summary>Reads the volume / part / book number a title states ("Vol. 3", "Book Two", "Part One", "No. 4"). Pure.</summary>
    public static partial class VolumeNumbers
    {
        /// <summary>The volume/part number a title states ("Vol. 3", "Book Two", "Part One"), or null.</summary>
        /// <param name="title">The raw title.</param>
        /// <returns>The number, or null.</returns>
        public static int? Of(string title)
        {
            var m = Volume().Match(TitleNormalizer.Parenthetical().Replace(title, " "));
            return m.Success ? ParseNumber(m.Groups[2].Value) : null;
        }

        private static int? ParseNumber(string text)
        {
            if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n))
            {
                return n;
            }

            var words = new[] { "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve" };
            var ordinals = new[] { "first", "second", "third" };
            var romans = new[] { "i", "ii", "iii", "iv", "v", "vi", "vii", "viii", "ix", "x" };
            var w = text.ToLowerInvariant();
            var index = Array.IndexOf(words, w);
            if (index >= 0)
            {
                return index + 1;
            }

            index = Array.IndexOf(ordinals, w);
            if (index >= 0)
            {
                return index + 1;
            }

            index = Array.IndexOf(romans, w);
            return index >= 0 ? index + 1 : null;
        }

        [GeneratedRegex(@"\b(vol\.?|volume|book|part|no\.?)\s*(" + TitleNormalizer.NumberWords + @")\b", RegexOptions.IgnoreCase)]
        private static partial Regex Volume();
    }
}
