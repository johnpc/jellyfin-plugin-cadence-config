using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Jellyfin.Plugin.CadenceConfig.Scores
{
    /// <summary>
    /// Turns library titles and provider titles into comparable keys. Pure. Audiobook titles carry
    /// noise the catalogues don't — "(Unabridged)", "(Shadow of the Leviathan, Book 2)", ", Book 1", a
    /// subtitle after a colon, a leading article — so a title is compared through its normalised
    /// <see cref="Keys"/>: the whole title, and the parts before/after a ":" or " - " when present.
    /// </summary>
    public static partial class TitleNormalizer
    {
        private static readonly string[] Articles = { "the ", "a ", "an " };

        /// <summary>One comparable key: lower-case, no parentheticals/brackets, no ", Book N" tail, letters+digits only, single spaces, no leading article.</summary>
        /// <param name="title">The raw title.</param>
        /// <returns>The key; empty when nothing is left.</returns>
        public static string Normalize(string? title)
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                return string.Empty;
            }

            var text = Parenthetical().Replace(title, " ");
            text = VolumeTail().Replace(text, " ");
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

        /// <summary>The keys a library title may be recognised by: the whole title (<see cref="TitleKeys.Full"/>), and when it has a
        /// ":" / " - " subtitle, the part before it (<see cref="TitleKeys.Head"/>, e.g. the title without its series blurb) and the part
        /// after it (<see cref="TitleKeys.Tail"/>, e.g. the book inside "Series: Book"). <see cref="TitleKeys.TailDescribes"/> says
        /// which of those two shapes the title has: a tail that opens with "A"/"An" or carries a genre/format word is a blurb.</summary>
        /// <param name="title">The raw title.</param>
        /// <returns>The keys; head/tail are empty when absent or identical to the full key.</returns>
        public static TitleKeys Keys(string? title)
        {
            var full = Normalize(title);
            var cut = SubtitleCut(title ?? string.Empty);
            if (cut < 0)
            {
                return new TitleKeys(full, string.Empty, string.Empty);
            }

            var rawTail = title![(cut + 1)..].TrimStart('-', ' ');
            var head = Normalize(title[..cut]);
            var tail = Normalize(rawTail);
            return new TitleKeys(full, head == full ? string.Empty : head, tail == full ? string.Empty : tail, Blurb().IsMatch(rawTail));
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

        [GeneratedRegex(@",\s*(book|vol\.?|volume|part|no\.?)\s*\d+\w*\s*$", RegexOptions.IgnoreCase)]
        private static partial Regex VolumeTail();

        [GeneratedRegex(@"^(a|an)\s|\b(novel|novella|mystery|mysteries|thriller|memoir|story|stories|tale|tales|edition|unabridged|abridged|book|books|volume|vol|series|saga|chronicles|cycle|trilogy|collection)\b", RegexOptions.IgnoreCase)]
        private static partial Regex Blurb();

        [GeneratedRegex(@"(?<=\w)'(?=\w)")]
        private static partial Regex Apostrophe();

        [GeneratedRegex(@"\s+")]
        private static partial Regex Spaces();
    }
}
