using System;
using System.Text;

namespace Jellyfin.Plugin.CadenceConfig.Scores
{
    /// <summary>Spelling slack for comparing two WHOLE titles — see <see cref="Of"/>. Pure.</summary>
    public static class LooseTitle
    {
        /// <summary>A key with spelling slack: the stopwords "the/a/an/and/of" dropped, a plural "s" trimmed from words of four
        /// letters or more, and the spaces removed — so "fate of human societies" and "fates of human societies", or "4 hour
        /// workweek" and "4 hour work week", read the same. Used ONLY to compare two whole titles.</summary>
        /// <param name="key">A normalised key.</param>
        /// <returns>The loose form.</returns>
        public static string Of(string key)
        {
            var sb = new StringBuilder(key.Length);
            foreach (var word in key.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                if (word is "the" or "a" or "an" or "and" or "of")
                {
                    continue;
                }

                sb.Append(word.Length >= 4 && word.EndsWith('s') && !word.EndsWith("ss", StringComparison.Ordinal) ? word[..^1] : word);
            }

            return sb.ToString();
        }
    }
}
