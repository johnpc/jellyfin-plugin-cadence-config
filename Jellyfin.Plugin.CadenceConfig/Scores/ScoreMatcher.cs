using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Jellyfin.Plugin.CadenceConfig.Scores
{
    /// <summary>
    /// Picks the one provider hit that IS the library's book, or nothing. Conservative on purpose: a
    /// wrong score on a book is worse than no score. A hit matches when its normalised title equals the
    /// library title (1.0); or equals the title's tail when that tail is a book, not a blurb (0.9, "Series: Book");
    /// or — when the tail IS a blurb such as "A Novel" / "Mistborn, Book 1" / "Penguin Classics" — its head (0.85);
    /// or is the swapped shape "Series: Title" of a library "Title: Series, Book N" (0.85); or the library title is
    /// the hit's own head before a real subtitle separator ("All Quiet on the Western Front: A Novel", 0.8); or the
    /// two share a head ("Atomic Habits: Tiny Changes…" vs "Atomic habits: An Easy &amp; Proven Way…") when the
    /// catalogue KNOWS the hit is a standalone work — not a compilation, in no series — so a series page can never
    /// score one of its books (0.8). The author's surname must agree (any library author vs any hit author; without
    /// a library author only the whole title will do, unless the title's tail IS the hit's author — "Night Road -
    /// Kristin Hannah"), the hit needs at least <see cref="MinCount"/> ratings, volume numbers must agree when both
    /// state one, and hits that read as commentary, collections, compilations or split editions are refused.
    /// Among matches the highest title score wins, then the one with the most ratings.
    /// </summary>
    public static class ScoreMatcher
    {
        /// <summary>Fewer ratings than this is noise (one reader's 3.0 on a box set), not a community score.</summary>
        public const int MinCount = 5;

        private const double Exact = 1.0;
        private const double TailExact = 0.9;
        private const double HeadExact = 0.85;
        private const double Swapped = 0.85;
        private const double Prefix = 0.8;
        private const double SharedHead = 0.8;

        // "The Final Empire (3 of 3)": a split edition, never the book.
        private static readonly Regex SplitEdition = new(@"\(\s*\d+\s+of\s+\d+\s*\)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        // "Dune, Part 2", "…, Disc 4", "…, Vol. 3": a numbered part — a fragment unless the library title states a volume too
        // (then the numbers must agree, see VolumesDisagree).
        private static readonly Regex NumberedPart = new(@",\s*(part|vol\.?|volume|disc)\s*(" + TitleNormalizer.NumberWords + @")\b\s*$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly string[] DerivativeMarkers =
        {
            "summary", "analysis", "study guide", "workbook", "sparknotes", "cliffsnotes", "cliffs notes", "guide to", "companion to", "lessons from", "conversation starters", "sidekick",
            "box set", "boxed set", "boxset", "collection", "complete set", "omnibus", "trilogy", "series", "books 1", "bundle", "anthology",
        };

        /// <summary>Chooses the hit that is the book.</summary>
        /// <param name="title">The library title.</param>
        /// <param name="author">The library author field, or empty.</param>
        /// <param name="candidates">The provider's hits.</param>
        /// <returns>The match, or null when no hit is confident.</returns>
        public static ScoreCandidate? Pick(string title, string? author, IEnumerable<ScoreCandidate> candidates)
        {
            var keys = TitleNormalizer.Keys(title, author);
            var surnames = LibraryAuthors.Surnames(author);
            var authorNames = LibraryAuthors.Names(author).Select(TitleNormalizer.Normalize).ToList();

            // "Albert Camus: The Plague, The Outsider & More" — a head that is the author's name titles a compilation, not a book.
            if (keys.Head.Length > 0 && authorNames.Contains(keys.Head, StringComparer.Ordinal))
            {
                keys = keys with { Head = string.Empty };
            }

            var libraryTitle = TitleNormalizer.LibraryTitle(title, author);
            var libraryVolume = VolumeNumbers.Of(libraryTitle);
            ScoreCandidate? best = null;
            var bestScore = 0.0;
            foreach (var candidate in candidates)
            {
                var score = TitleScore(keys, candidate);
                var agrees = surnames.Count == 0 ? AuthorlessAgrees(keys, candidate, ref score) : AuthorAgrees(surnames, candidate);
                if (score < Prefix || !Rated(candidate) || !agrees || IsDerivative(keys.Full, surnames, candidate)
                    || IsFragment(libraryTitle, candidate.Title) || VolumesDisagree(libraryVolume, candidate.Title))
                {
                    continue;
                }

                if (best == null || score > bestScore || (score == bestScore && candidate.Count > best.Count))
                {
                    best = candidate;
                    bestScore = score;
                }
            }

            return best;
        }

        /// <summary>How well a hit fits the library title: 1 whole-title match, 0.9 the tail (a book inside "Series: Book"), 0.85 the head
        /// when the tail is a blurb, 0.85 the swapped "Series: Title", 0.8 the library title is the hit's head, 0.8 shared heads on a
        /// known-standalone hit, else 0.</summary>
        /// <param name="keys">The library title's keys.</param>
        /// <param name="candidate">The hit.</param>
        /// <returns>The score.</returns>
        public static double TitleScore(TitleKeys keys, ScoreCandidate candidate)
        {
            var key = TitleNormalizer.Normalize(candidate.Title);
            if (key.Length == 0 || keys.Full.Length == 0)
            {
                return 0;
            }

            if (key == keys.Full)
            {
                return Exact;
            }

            var headSubstantial = keys.Head.Length > 0 && IsSubstantial(keys.Head);
            if (keys.Tail.Length > 0 && key == keys.Tail && !keys.TailDescribes && IsSubstantial(keys.Tail))
            {
                return TailExact;
            }

            if (headSubstantial && key == keys.Head && keys.TailDescribes)
            {
                return HeadExact;
            }

            if (headSubstantial && keys.Tail.Length > 0 && TitleNormalizer.CandidateTail(candidate.Title) == keys.Head && TitleNormalizer.CandidateHead(candidate.Title) == keys.Tail)
            {
                return Swapped;
            }

            var candidateHead = TitleNormalizer.CandidateHead(candidate.Title);
            if (IsSubstantial(keys.Full) && candidateHead == keys.Full)
            {
                return Prefix;
            }

            // "Title: Subtitle" on both sides (or the hit is just the title) — only when the catalogue says the hit is standalone,
            // so "The Wheel of Time: The Eye of the World" can never take a "The Wheel of Time: …" sibling or the series page.
            if (headSubstantial && (key == keys.Head || candidateHead == keys.Head) && (keys.TailDescribes || candidate.KnownStandalone))
            {
                return SharedHead;
            }

            return 0;
        }

        /// <summary>True when a hit's title reads as commentary on, or a collection containing, the book rather than the book — or the
        /// catalogue flags it as a compilation.</summary>
        /// <param name="libraryKey">The library title, normalised.</param>
        /// <param name="surnames">The library authors' surnames.</param>
        /// <param name="candidate">The hit.</param>
        /// <returns>True to refuse the hit.</returns>
        public static bool IsDerivative(string libraryKey, IReadOnlyList<string> surnames, ScoreCandidate candidate)
        {
            if (candidate.IsCompilation == true)
            {
                return true;
            }

            var key = TitleNormalizer.Normalize(candidate.Title);
            var padded = $" {key} ";
            var libraryPadded = $" {libraryKey} ";

            // "Project Hail Mary / Artemis / The Martian" is several works, whatever its ratings say.
            if (candidate.Title.Contains('/', StringComparison.Ordinal) && !candidate.Title.Contains("//", StringComparison.Ordinal) && !libraryKey.Contains('/', StringComparison.Ordinal))
            {
                return true;
            }

            foreach (var marker in DerivativeMarkers)
            {
                if (padded.Contains($" {marker} ", StringComparison.Ordinal) && !libraryPadded.Contains($" {marker} ", StringComparison.Ordinal))
                {
                    return true;
                }
            }

            // "Toni Morrison's Beloved", "… by Andy Weir" — the possessive survives normalisation as a trailing s.
            return surnames.Any(surname =>
                (padded.Contains($" {surname} ", StringComparison.Ordinal) || padded.Contains($" {surname}s ", StringComparison.Ordinal))
                && !libraryPadded.Contains($" {surname} ", StringComparison.Ordinal));
        }

        /// <summary>Compatibility overload: one surname.</summary>
        /// <param name="libraryKey">The library title, normalised.</param>
        /// <param name="surname">The library author's surname, or empty.</param>
        /// <param name="candidateTitle">The hit's raw title.</param>
        /// <returns>True to refuse the hit.</returns>
        public static bool IsDerivative(string libraryKey, string surname, string candidateTitle) =>
            IsDerivative(libraryKey, surname.Length == 0 ? Array.Empty<string>() : new[] { surname }, new ScoreCandidate(candidateTitle, Array.Empty<string>(), null, 0, string.Empty));

        /// <summary>True when the hit is a split or fragment edition — "(3 of 3)", or a numbered ", Part 2" / ", Disc 4" / ", Vol. 3" when
        /// the library title states no volume of its own — and the library title is not.</summary>
        /// <param name="libraryTitle">The raw library title.</param>
        /// <param name="candidateTitle">The hit's raw title.</param>
        /// <returns>True to refuse the hit.</returns>
        public static bool IsFragment(string libraryTitle, string candidateTitle)
        {
            if (SplitEdition.IsMatch(candidateTitle) && !SplitEdition.IsMatch(libraryTitle))
            {
                return true;
            }

            return NumberedPart.IsMatch(candidateTitle) && VolumeNumbers.Of(libraryTitle) == null;
        }

        private static bool VolumesDisagree(int? libraryVolume, string candidateTitle)
        {
            var candidateVolume = VolumeNumbers.Of(candidateTitle);
            return libraryVolume != null && candidateVolume != null && libraryVolume != candidateVolume;
        }

        private static bool Rated(ScoreCandidate c) => c.Rating is > 0 && c.Count >= MinCount;

        private static bool AuthorAgrees(IReadOnlyList<string> surnames, ScoreCandidate candidate)
        {
            var tokens = candidate.Authors.SelectMany(a => TitleNormalizer.Normalize(a).Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToHashSet(StringComparer.Ordinal);
            return surnames.Any(tokens.Contains);
        }

        /// <summary>Without a library author only the whole title counts — unless the title's tail IS one of the hit's authors
        /// ("Night Road - Kristin Hannah" with no AlbumArtist), in which case the head is the title and the author agrees.</summary>
        private static bool AuthorlessAgrees(TitleKeys keys, ScoreCandidate candidate, ref double score)
        {
            if (score >= Exact)
            {
                return true;
            }

            if (keys.Tail.Length > 0 && keys.Head.Length > 0 && IsSubstantial(keys.Head)
                && candidate.Authors.Any(a => TitleNormalizer.Normalize(a) == keys.Tail)
                && TitleNormalizer.Normalize(candidate.Title) == keys.Head)
            {
                score = HeadExact;
                return true;
            }

            return false;
        }

        /// <summary>A key worth matching on its own: two or more words, or six or more letters ("beloved" yes, "dune" no).</summary>
        private static bool IsSubstantial(string key) => key.Contains(' ', StringComparison.Ordinal) || key.Length >= 6;
    }
}
