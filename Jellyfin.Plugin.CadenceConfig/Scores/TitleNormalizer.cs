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

        /// <summary>The title to SEND to a catalogue: the raw title without parentheticals and without a ", Book N" tail
        /// ("Harry Potter and the Sorcerer's Stone, Book 1" → "Harry Potter and the Sorcerer's Stone"). Open Library returns
        /// nothing at all for the raw form; matching still runs against the original title's keys.</summary>
        /// <param name="title">The raw library title.</param>
        /// <returns>The query title (the raw title when nothing was removed or nothing would be left).</returns>
        public static string SearchTitle(string title)
        {
            var cleaned = Spaces().Replace(VolumeTail().Replace(Parenthetical().Replace(title, " "), " "), " ").Trim();
            return cleaned.Length == 0 ? title.Trim() : cleaned;
        }

        /// <summary>The normalised key of a catalogue title's own head — the part before its first ":" / " - " / "," / "(" — or
        /// empty when the title has no such subtitle. A longer hit may stand for the library title only when THIS equals it:
        /// "All Quiet on the Western Front: A Novel" yes, "Harry Potter and the Philosopher's Stone" (for "Harry Potter") no.</summary>
        /// <param name="candidateTitle">The hit's raw title.</param>
        /// <returns>The head key, or empty.</returns>
        public static string CandidateHead(string candidateTitle)
        {
            var cuts = new[] { candidateTitle.IndexOf(':', StringComparison.Ordinal), candidateTitle.IndexOf(" - ", StringComparison.Ordinal), candidateTitle.IndexOf(',', StringComparison.Ordinal), candidateTitle.IndexOf('(', StringComparison.Ordinal) }
                .Where(i => i > 0).ToList();
            return cuts.Count == 0 ? string.Empty : Normalize(candidateTitle[..cuts.Min()]);
        }

        /// <summary>The normalised key of a catalogue title's part AFTER its first ":" / " - " subtitle separator, or empty. With
        /// <see cref="CandidateHead"/> it recognises the swapped shape "Series: Title" for a library "Title: Series, Book N".</summary>
        /// <param name="candidateTitle">The hit's raw title.</param>
        /// <returns>The tail key, or empty.</returns>
        public static string CandidateTail(string candidateTitle)
        {
            var cut = SubtitleCut(candidateTitle);
            return cut < 0 ? string.Empty : Normalize(candidateTitle[(cut + 1)..].TrimStart('-', ' '));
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

        // A blurb tail: "A Novel" / "An Ana and Din Mystery" (opens with a/an, ENDS in a genre word); "Mistborn, Book 1" /
        // "Book Three of the Stormlight Archive" / "Being the Second Part of The Lord of the Rings" (an edition word with
        // its number, either order, or Tolkien's "Being …"); or nothing but edition words ("Unabridged", "Deluxe Edition"). NOT "A Hat Full of Sky", "The Book of Dust", "A Game of Thrones" — those are books.
        [GeneratedRegex(
            @"^(a|an)\b.*\b(novel|novella|mystery|mysteries|thriller|memoir|story|stories|tale|tales)\s*$"
            + @"|\b(book|books|vol|volume|part|no)\.?\s*(\d+|one|two|three|four|five|six|seven|eight|nine|ten|eleven|twelve|first|second|third|i{1,3}|iv|vi{0,3}|ix|x)\b"
            + @"|\b(first|second|third|fourth|fifth|sixth|seventh|eighth|ninth|tenth)\s+(part|book|volume)\b|^being\b"
            + @"|^(?:(?:the|a|an|unabridged|abridged|edition|deluxe|collection|collectors?|anniversary|special|complete|illustrated|annotated|revised|expanded|\d+(?:st|nd|rd|th))\s*)+$",
            RegexOptions.IgnoreCase)]
        private static partial Regex Blurb();

        [GeneratedRegex(@"(?<=\w)'(?=\w)")]
        private static partial Regex Apostrophe();

        [GeneratedRegex(@"\s+")]
        private static partial Regex Spaces();
    }
}
