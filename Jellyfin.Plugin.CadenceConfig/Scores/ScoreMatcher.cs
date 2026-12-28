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
    /// </summary>
    public static class ScoreMatcher
    {
        private const double Exact = 1.0;
        private const double Prefix = 0.8;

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
            foreach (var candidate in candidates)
            {
                var score = TitleScore(variants, candidate.Title);
                if (score < Prefix || !Rated(candidate) || !AuthorAgrees(surname, candidate, score))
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
