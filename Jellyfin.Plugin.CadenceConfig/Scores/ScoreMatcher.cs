using System;
using System.Collections.Generic;
using System.Linq;

namespace Jellyfin.Plugin.CadenceConfig.Scores
{
    /// <summary>
    /// Picks the one provider hit that IS the library's book, or nothing. Conservative on purpose: a
    /// wrong score on a book is worse than no score. A hit matches when its normalised title equals the
    /// library title (1.0), or equals the title's tail (0.9, "Series: Book") or — only when the tail is a blurb
    /// such as "A Novel" / "An Ana and Din Mystery" — its head (0.85), or extends the whole title by a subtitle
    /// only the catalogue carries (0.8). A head or tail counts only when it is substantial (two words or six
    /// letters), so "Dune: House Atreides" never inherits Frank Herbert's "Dune", and a series page never
    /// scores one of its books. The author surname must agree (without a library
    /// author only the whole title will do), the hit needs at least <see cref="MinCount"/> ratings, and hits
    /// that read as commentary or collections — "Summary and Analysis of … by Andy Weir", "Toni Morrison's
    /// Beloved", "Box Set", "Books 1-3", "A / B / C" — are refused unless the library title says the same.
    /// Among matches the highest title score wins, then the one with the most ratings.
    /// </summary>
    public static class ScoreMatcher
    {
        /// <summary>Fewer ratings than this is noise (one reader's 3.0 on a box set), not a community score.</summary>
        public const int MinCount = 5;

        private const double Exact = 1.0;
        private const double TailExact = 0.9;
        private const double HeadExact = 0.85;
        private const double Prefix = 0.8;

        private static readonly string[] DerivativeMarkers =
        {
            "summary", "analysis", "study guide", "workbook", "sparknotes", "cliffsnotes", "cliffs notes", "guide to", "companion to", "lessons from", "conversation starters", "sidekick",
            "box set", "boxed set", "boxset", "collection", "complete set", "omnibus", "trilogy", "series", "books 1", "bundle", "anthology",
        };

        /// <summary>Chooses the hit that is the book.</summary>
        /// <param name="title">The library title.</param>
        /// <param name="author">The library author, or empty.</param>
        /// <param name="candidates">The provider's hits.</param>
        /// <returns>The match, or null when no hit is confident.</returns>
        public static ScoreCandidate? Pick(string title, string? author, IEnumerable<ScoreCandidate> candidates)
        {
            var keys = TitleNormalizer.Keys(title);
            var surname = TitleNormalizer.Surname(author);
            ScoreCandidate? best = null;
            var bestScore = 0.0;
            foreach (var candidate in candidates)
            {
                var score = TitleScore(keys, candidate.Title);
                if (score < Prefix || !Rated(candidate) || !AuthorAgrees(surname, candidate, score) || IsDerivative(keys.Full, surname, candidate.Title))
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

        /// <summary>How well a hit's title fits the library title: 1 whole-title match, 0.9 the tail, 0.85 the head, 0.8 the hit extends the whole title by a subtitle, else 0.</summary>
        /// <param name="keys">The library title's keys.</param>
        /// <param name="candidateTitle">The hit's raw title.</param>
        /// <returns>The score.</returns>
        public static double TitleScore(TitleKeys keys, string candidateTitle)
        {
            var key = TitleNormalizer.Normalize(candidateTitle);
            if (key.Length == 0 || keys.Full.Length == 0)
            {
                return 0;
            }

            if (key == keys.Full)
            {
                return Exact;
            }

            if (keys.Tail.Length > 0 && key == keys.Tail && IsSubstantial(keys.Tail))
            {
                return TailExact;
            }

            // The head stands for the book only when the tail is a blurb ("A Drop of Corruption: An Ana and Din Mystery");
            // in "The Wheel of Time: The Eye of the World" the head is the SERIES and its page must not score the book.
            if (keys.Head.Length > 0 && key == keys.Head && keys.TailDescribes && IsSubstantial(keys.Head))
            {
                return HeadExact;
            }

            // Only a LONGER hit may match by prefix (it carries a subtitle the library dropped). A shorter hit
            // that merely begins the library title is the series or a parent work — never the book.
            return IsWordPrefix(keys.Full, key) ? Prefix : 0;
        }

        /// <summary>True when a hit's title reads as commentary on, or a collection containing, the book rather than the book:
        /// it carries a derivative marker ("summary", "box set", …), joins several works with " / ", or names the author
        /// ("… by Andy Weir", "Toni Morrison's Beloved") when the library title does none of that.</summary>
        /// <param name="libraryKey">The library title, normalised.</param>
        /// <param name="surname">The library author's surname, or empty.</param>
        /// <param name="candidateTitle">The hit's raw title.</param>
        /// <returns>True to refuse the hit.</returns>
        public static bool IsDerivative(string libraryKey, string surname, string candidateTitle)
        {
            var key = TitleNormalizer.Normalize(candidateTitle);
            var padded = $" {key} ";
            var libraryPadded = $" {libraryKey} ";

            // "Project Hail Mary / Artemis / The Martian" is several works, whatever its ratings say.
            if (candidateTitle.Contains('/', StringComparison.Ordinal) && !candidateTitle.Contains("//", StringComparison.Ordinal) && !libraryKey.Contains('/', StringComparison.Ordinal))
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

            // The possessive survives normalisation as a trailing s ("toni morrisons beloved").
            return surname.Length > 0
                && (padded.Contains($" {surname} ", StringComparison.Ordinal) || padded.Contains($" {surname}s ", StringComparison.Ordinal))
                && !libraryPadded.Contains($" {surname} ", StringComparison.Ordinal);
        }

        private static bool Rated(ScoreCandidate c) => c.Rating is > 0 && c.Count >= MinCount;

        private static bool AuthorAgrees(string surname, ScoreCandidate candidate, double titleScore)
        {
            if (surname.Length == 0)
            {
                return titleScore >= Exact;
            }

            return candidate.Authors.Any(a => TitleNormalizer.Normalize(a).Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains(surname, StringComparer.Ordinal));
        }

        /// <summary>A key worth matching on its own: two or more words, or six or more letters ("beloved" yes, "dune" no).</summary>
        private static bool IsSubstantial(string key) => key.Contains(' ', StringComparison.Ordinal) || key.Length >= 6;

        /// <summary>True when <c>longer</c> starts with <c>shorter</c> at a word boundary and shorter is substantial.</summary>
        private static bool IsWordPrefix(string shorter, string longer)
        {
            if (shorter.Length >= longer.Length || !longer.StartsWith(shorter, StringComparison.Ordinal) || longer[shorter.Length] != ' ')
            {
                return false;
            }

            return IsSubstantial(shorter);
        }
    }
}
