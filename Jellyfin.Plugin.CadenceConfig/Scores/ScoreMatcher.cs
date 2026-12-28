using System;
using System.Collections.Generic;
using System.Linq;

namespace Jellyfin.Plugin.CadenceConfig.Scores
{
    /// <summary>
    /// Picks the one provider hit that IS the library's book, or nothing. Conservative on purpose: a
    /// wrong score on a book is worse than no score. A hit matches when a normalised title variant equals
    /// the hit's title (or one is a prefix of the other, for a subtitle only one side carries) AND the
    /// author surname agrees — unless the library has no author, in which case only an exact title will do.
    /// Among matches, the exact-title hit wins, then the one with the most ratings. Hits without ratings never win.
    /// Catalogues rank commentary above the work itself ("Summary and Analysis of … by Andy Weir", "Toni
    /// Morrison's Beloved", "Study Guide to …"), so a hit whose title names the author or reads as a
    /// derivative is refused unless the library title does the same.
    /// </summary>
    public static class ScoreMatcher
    {
        private const double Exact = 1.0;
        private const double Prefix = 0.8;

        private static readonly string[] DerivativeMarkers =
        {
            "summary", "analysis", "study guide", "workbook", "sparknotes", "cliffsnotes", "cliffs notes", "guide to", "companion to", "lessons from", "conversation starters", "sidekick",
        };

        /// <summary>Chooses the hit that is the book.</summary>
        /// <param name="title">The library title.</param>
        /// <param name="author">The library author, or empty.</param>
        /// <param name="candidates">The provider's hits.</param>
        /// <returns>The match, or null when no hit is confident.</returns>
        public static ScoreCandidate? Pick(string title, string? author, IEnumerable<ScoreCandidate> candidates)
        {
            var variants = TitleNormalizer.Variants(title);
            var surname = TitleNormalizer.Surname(author);
            ScoreCandidate? best = null;
            var bestScore = 0.0;
            var libraryKey = TitleNormalizer.Normalize(title);
            foreach (var candidate in candidates)
            {
                var score = TitleScore(variants, candidate.Title);
                if (score < Prefix || !Rated(candidate) || !AuthorAgrees(surname, candidate, score) || IsDerivative(libraryKey, surname, candidate.Title))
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

        /// <summary>How well a hit's title fits the library title: 1 exact, 0.8 prefix either way, else 0.</summary>
        /// <param name="variants">The library title's normalised variants.</param>
        /// <param name="candidateTitle">The hit's raw title.</param>
        /// <returns>The score.</returns>
        public static double TitleScore(IReadOnlyList<string> variants, string candidateTitle)
        {
            var key = TitleNormalizer.Normalize(candidateTitle);
            if (key.Length == 0)
            {
                return 0;
            }

            var score = 0.0;
            foreach (var variant in variants)
            {
                if (variant == key)
                {
                    return Exact;
                }

                if (IsWordPrefix(variant, key) || IsWordPrefix(key, variant))
                {
                    score = Math.Max(score, Prefix);
                }
            }

            return score;
        }

        /// <summary>True when a hit's title reads as commentary on the book rather than the book: it carries a
        /// derivative marker ("summary", "study guide", …) or names the author ("… by Andy Weir", "Toni Morrison's
        /// Beloved") when the library title does neither.</summary>
        /// <param name="libraryKey">The library title, normalised.</param>
        /// <param name="surname">The library author's surname, or empty.</param>
        /// <param name="candidateTitle">The hit's raw title.</param>
        /// <returns>True to refuse the hit.</returns>
        public static bool IsDerivative(string libraryKey, string surname, string candidateTitle)
        {
            var key = TitleNormalizer.Normalize(candidateTitle);
            var padded = $" {key} ";
            var libraryPadded = $" {libraryKey} ";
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

        private static bool Rated(ScoreCandidate c) => c.Rating is > 0 && c.Count > 0;

        private static bool AuthorAgrees(string surname, ScoreCandidate candidate, double titleScore)
        {
            if (surname.Length == 0)
            {
                return titleScore >= Exact;
            }

            return candidate.Authors.Any(a => TitleNormalizer.Normalize(a).Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains(surname, StringComparer.Ordinal));
        }

        /// <summary>True when <c>longer</c> starts with <c>shorter</c> at a word boundary and shorter is substantial (≥ 2 words or ≥ 8 chars).</summary>
        private static bool IsWordPrefix(string shorter, string longer)
        {
            if (shorter.Length >= longer.Length || !longer.StartsWith(shorter, StringComparison.Ordinal) || longer[shorter.Length] != ' ')
            {
                return false;
            }

            return shorter.Contains(' ', StringComparison.Ordinal) || shorter.Length >= 8;
        }
    }
}
