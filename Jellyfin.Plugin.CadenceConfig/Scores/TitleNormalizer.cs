using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Jellyfin.Plugin.CadenceConfig.Scores
{
    /// <summary>
    /// Turns library titles and provider titles into comparable keys. Pure. Audiobook titles carry
    /// noise the catalogues don't — "(Unabridged)", "(Shadow of the Leviathan, Book 2)", a subtitle
    /// after a colon, a leading article — so a title is compared through its normalised variants.
    /// </summary>
    public static partial class TitleNormalizer
    {
        private static readonly string[] Articles = { "the ", "a ", "an " };

        /// <summary>One comparable key: lower-case, no parentheticals/brackets, letters+digits only, single spaces, no leading article.</summary>
        /// <param name="title">The raw title.</param>
        /// <returns>The key; empty when nothing is left.</returns>
        public static string Normalize(string? title)
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                return string.Empty;
            }

            var text = Parenthetical().Replace(title, " ");
            text = text.Replace('’', '\'').Replace('&', ' ');
            text = Apostrophe().Replace(text, string.Empty);
            var sb = new StringBuilder(text.Length);
            foreach (var ch in text.ToLowerInvariant())
            {
                sb.Append(char.IsLetterOrDigit(ch) ? ch : ' ');
            }

            var key = Spaces().Replace(sb.ToString(), " ").Trim();
            foreach (var article in Articles)
            {
                if (key.StartsWith(article, StringComparison.Ordinal) && key.Length > article.Length)
                {
                    key = key[article.Length..];
                    break;
                }
            }

            return key;
        }

        /// <summary>The keys a library title may match under: the whole title, then the part before a ":" / " - " subtitle.</summary>
        /// <param name="title">The raw title.</param>
        /// <returns>Distinct non-empty keys, most specific first.</returns>
        public static IReadOnlyList<string> Variants(string? title)
        {
            var variants = new List<string>(2);
            var full = Normalize(title);
            if (full.Length > 0)
            {
                variants.Add(full);
            }

            var cut = SubtitleCut(title ?? string.Empty);
            var head = cut < 0 ? string.Empty : Normalize(title![..cut]);
            if (head.Length > 0 && !variants.Contains(head, StringComparer.Ordinal))
            {
                variants.Add(head);
            }

            return variants;
        }

        /// <summary>The comparable surname of an author ("Erich Maria Remarque" → "remarque"; "Ezra Klein, Derek Thompson" → "klein").</summary>
        /// <param name="author">The raw author (the first of a comma list is used).</param>
        /// <returns>The lower-case surname, or empty.</returns>
        public static string Surname(string? author)
        {
            if (string.IsNullOrWhiteSpace(author))
            {
                return string.Empty;
            }

            var first = author.Split(',', ';', '&')[0];
            var words = Normalize(first).Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return words.Length == 0 ? string.Empty : words[^1];
        }

        private static int SubtitleCut(string title)
        {
            var colon = title.IndexOf(':', StringComparison.Ordinal);
            var dash = title.IndexOf(" - ", StringComparison.Ordinal);
            if (colon < 0)
            {
                return dash;
            }

            return dash < 0 ? colon : Math.Min(colon, dash);
        }

        [GeneratedRegex(@"\([^)]*\)|\[[^\]]*\]")]
        private static partial Regex Parenthetical();

        [GeneratedRegex(@"(?<=\w)'(?=\w)")]
        private static partial Regex Apostrophe();

        [GeneratedRegex(@"\s+")]
        private static partial Regex Spaces();
    }
}
