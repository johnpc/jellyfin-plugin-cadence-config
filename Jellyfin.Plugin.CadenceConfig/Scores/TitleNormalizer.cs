using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Jellyfin.Plugin.CadenceConfig.Scores
{
    /// <summary>
    /// Turns library titles and provider titles into comparable keys. Pure. Audiobook titles carry
    /// noise the catalogues don't — "(Unabridged)", "(Shadow of the Leviathan, Book 2)", ", Book 1", a
    /// leading track number "01 ", a trailing " - Author", a leading "Author's ", a subtitle after a colon
    /// — so a title is compared through its normalised <see cref="Keys"/>: the whole title, and the parts
    /// before/after a ":" / " - " when present.
    /// </summary>
    public static partial class TitleNormalizer
    {
        /// <summary>Digits, number words, ordinals and small roman numerals, as a regex alternation.</summary>
        internal const string NumberWords = @"\d+|one|two|three|four|five|six|seven|eight|nine|ten|eleven|twelve|first|second|third|i{1,3}|iv|vi{0,3}|ix|x";

        private static readonly string[] Articles = { "the ", "a ", "an " };

        /// <summary>One comparable key: lower-case, accents folded, no parentheticals/brackets, no leading track number, no ", Book N" tail, letters+digits only, single spaces, no leading article.</summary>
        /// <param name="title">The raw title.</param>
        /// <returns>The key; empty when nothing is left.</returns>
        public static string Normalize(string? title)
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                return string.Empty;
            }

            var text = Parenthetical().Replace(title, " ");
            text = TrackNumber().Replace(text, string.Empty);
            text = VolumeTail().Replace(text, " ");
            text = Fold(text).Replace('&', ' ');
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

        /// <summary>The library title with its author noise removed: a trailing " - Author" or a leading "Author's " that names one of
        /// the library's own authors ("Night Road - Kristin Hannah", "George Orwell's 1984"), plus a leading track number.</summary>
        /// <param name="title">The raw library title.</param>
        /// <param name="author">The library author field, or empty.</param>
        /// <returns>The title to work with.</returns>
        public static string LibraryTitle(string title, string? author)
        {
            var text = TrackNumber().Replace(title.Trim(), string.Empty);
            var names = LibraryAuthors.Names(author).Select(Normalize).Where(n => n.Length > 0).ToList();
            var dash = text.LastIndexOf(" - ", StringComparison.Ordinal);
            if (dash > 0 && names.Contains(Normalize(text[(dash + 3)..]), StringComparer.Ordinal))
            {
                text = text[..dash].Trim();
            }

            var possessive = Possessive().Match(text);
            if (possessive.Success && names.Contains(Normalize(possessive.Groups[1].Value), StringComparer.Ordinal) && possessive.Length < text.Length)
            {
                text = text[possessive.Length..].Trim();
            }

            return text;
        }

        /// <summary>The title to SEND to a catalogue: author noise, parentheticals, a ", Book N" tail and a blurb subtitle ("…: International
        /// Edition", "…: A Full Cast Production") removed — Open Library returns nothing for the raw form and Hardcover ranks junk.</summary>
        /// <param name="title">The raw library title.</param>
        /// <param name="author">The library author field, or empty.</param>
        /// <returns>The query title (never empty while the title has letters).</returns>
        public static string SearchTitle(string title, string? author = null)
        {
            var text = LibraryTitle(title, author);
            var cleaned = Spaces().Replace(VolumeTail().Replace(Parenthetical().Replace(text, " "), " "), " ").Trim();
            var cut = SubtitleCut(cleaned);
            if (cut > 0 && Blurb().IsMatch(cleaned[(cut + 1)..].TrimStart('-', ' ')))
            {
                // Keep a tail that is NOTHING BUT a volume ("…: Vol. 5 (Unabridged)"): the catalogue lists the series' volumes under
                // the series name and a bare head would return the first few, not Vol. 5.
                var tailKey = Normalize(cleaned[(cut + 1)..]);
                var volume = BareVolume().IsMatch(tailKey) ? VolumeNumbers.Of(cleaned[(cut + 1)..]) : null;
                cleaned = cleaned[..cut].Trim() + (volume == null ? string.Empty : $", Vol. {volume}");
            }

            return cleaned.Length == 0 ? title.Trim() : cleaned;
        }

        /// <summary>The raw part of a library title before its ":" / " - " subtitle, or empty — a last-resort query for "Title: Long Subtitle".</summary>
        /// <param name="title">The raw library title.</param>
        /// <param name="author">The library author field, or empty.</param>
        /// <returns>The head text, or empty when the title has no subtitle.</returns>
        public static string HeadText(string title, string? author = null)
        {
            var text = Parenthetical().Replace(LibraryTitle(title, author), " ").Trim();
            var cut = SubtitleCut(text);
            return cut > 0 ? Spaces().Replace(text[..cut], " ").Trim() : string.Empty;
        }

        /// <summary>The normalised key of a catalogue title's own head — the part before its first ":" / " - " / "," / "(" / "! " /
        /// "? " — or empty when the title has no such subtitle.</summary>
        /// <param name="candidateTitle">The hit's raw title.</param>
        /// <returns>The head key, or empty.</returns>
        public static string CandidateHead(string candidateTitle)
        {
            var cuts = new[]
                {
                    candidateTitle.IndexOf(':', StringComparison.Ordinal), candidateTitle.IndexOf(" - ", StringComparison.Ordinal), candidateTitle.IndexOf(',', StringComparison.Ordinal),
                    candidateTitle.IndexOf('(', StringComparison.Ordinal), candidateTitle.IndexOf("! ", StringComparison.Ordinal), candidateTitle.IndexOf("? ", StringComparison.Ordinal),
                }
                .Where(i => i > 0).ToList();
            return cuts.Count == 0 ? string.Empty : Normalize(candidateTitle[..cuts.Min()]);
        }

        /// <summary>The normalised key of a catalogue title's part AFTER its first ":" / " - " subtitle separator, or empty.</summary>
        /// <param name="candidateTitle">The hit's raw title.</param>
        /// <returns>The tail key, or empty.</returns>
        public static string CandidateTail(string candidateTitle)
        {
            var cut = SubtitleCut(candidateTitle);
            return cut < 0 ? string.Empty : Normalize(candidateTitle[(cut + 1)..].TrimStart('-', ' '));
        }

        /// <summary>The keys a library title may be recognised by: the whole title (<see cref="TitleKeys.Full"/>), and when it has a
        /// ":" / " - " subtitle, the part before it (<see cref="TitleKeys.Head"/>) and the part after it (<see cref="TitleKeys.Tail"/>).
        /// <see cref="TitleKeys.TailDescribes"/> says whether the tail is a blurb/edition note rather than a book inside a series.</summary>
        /// <param name="title">The raw library title.</param>
        /// <param name="author">The library author field, or empty — used to strip "Title - Author" / "Author's Title".</param>
        /// <returns>The keys; head/tail are empty when absent or identical to the full key.</returns>
        public static TitleKeys Keys(string? title, string? author = null)
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                return new TitleKeys(string.Empty, string.Empty, string.Empty);
            }

            var text = LibraryTitle(title, author);
            var full = Normalize(text);
            var exclaims = Parenthetical().Replace(text, " ").TrimEnd().EndsWith('!') || Parenthetical().Replace(text, " ").TrimEnd().EndsWith('?');
            var cut = SubtitleCut(text);
            if (cut < 0)
            {
                return new TitleKeys(full, string.Empty, string.Empty, false, exclaims);
            }

            var rawTail = text[(cut + 1)..].TrimStart('-', ' ');
            var head = Normalize(text[..cut]);
            var tail = Normalize(rawTail);
            return new TitleKeys(full, head == full ? string.Empty : head, tail == full ? string.Empty : tail, Blurb().IsMatch(Parenthetical().Replace(rawTail, " ").Trim()), exclaims);
        }

        /// <summary>Parentheticals and brackets, including their contents.</summary>
        /// <returns>The regex.</returns>
        [GeneratedRegex(@"\([^)]*\)|\[[^\]]*\]")]
        internal static partial Regex Parenthetical();

        /// <summary>Runs of whitespace.</summary>
        /// <returns>The regex.</returns>
        [GeneratedRegex(@"\s+")]
        internal static partial Regex Spaces();

        private static string Fold(string text)
        {
            var decomposed = text.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(decomposed.Length);
            foreach (var ch in decomposed)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                {
                    sb.Append(ch);
                }
            }

            return sb.ToString().Normalize(NormalizationForm.FormC).Replace('’', '\'');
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

        /// <summary>A leading track number: "01 Spin" → "Spin". Not "1984".</summary>
        [GeneratedRegex(@"^\s*\d{1,2}\s+(?=[^\d\s])")]
        private static partial Regex TrackNumber();

        [GeneratedRegex(@"^([A-Z][\w.'’ -]*?)['’]s\s+", RegexOptions.CultureInvariant)]
        private static partial Regex Possessive();

        [GeneratedRegex(@",\s*(book|vol\.?|volume|part|no\.)\s*(" + NumberWords + @")\b[^,]*$", RegexOptions.IgnoreCase)]
        private static partial Regex VolumeTail();

        // A blurb tail: "A Novel" / "An Ana and Din Mystery" (opens with a/an, ENDS in a genre word); a lone genre word ("Stories");
        // "Mistborn, Book 1" / "Book Three of …" / "Being the Second Part of …" (an edition word with its number, either order); an
        // edition or format note ("Penguin Classics", "International Edition", "A New Translation", "A Full Cast Production",
        // "Expanded and Updated"); or nothing but edition words ("Unabridged"). NOT "A Hat Full of Sky", "The Book of Dust".
        [GeneratedRegex(
            @"^(a|an)\b.*\b(novel|novella|mystery|mysteries|thriller|memoir|story|stories|tale|tales)\s*$"
            + @"|^(stories|essays|poems|novellas|a novel|and other stories|and other clinical tales|and other essays)\s*$"
            + @"|\b(book|books|vol|volume|part|no)\.?\s*(" + NumberWords + @")\b"
            + @"|\b(first|second|third|fourth|fifth|sixth|seventh|eighth|ninth|tenth)\s+(part|book|volume)\b|^being\b"
            + @"|\b(translation|classics?|edition|production|dramati[sz]ation|adaptation|unabridged|abridged|updated|expanded|revised|annotated|illustrated|audiobook|audio|full cast|anniversary)\b"
            + @"|^(?:(?:the|a|an|unabridged|abridged|edition|deluxe|collection|collectors?|anniversary|special|complete|illustrated|annotated|revised|expanded|\d+(?:st|nd|rd|th))\s*)+$",
            RegexOptions.IgnoreCase)]
        private static partial Regex Blurb();

        [GeneratedRegex(@"^(vol|volume|book|part|no) (" + NumberWords + @")$")]
        private static partial Regex BareVolume();

        [GeneratedRegex(@"(?<=\w)'(?=\w)")]
        private static partial Regex Apostrophe();
    }
}
