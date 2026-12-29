using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Jellyfin.Plugin.CadenceConfig.Scores
{
    /// <summary>
    /// The hits a title match must still refuse: commentary and collections ("Summary and Analysis of … by Andy Weir",
    /// "Box Set", "A / B / C"), Hardcover-flagged compilations, split editions ("(3 of 3)"), numbered parts the library
    /// never asked for, and volumes that disagree. Pure; <see cref="ScoreMatcher"/> consults it after scoring a title.
    /// </summary>
    public static class HitFilters
    {
        // "The Final Empire (3 of 3)": a split edition, never the book.
        private static readonly Regex SplitEdition = new(@"\(\s*\d+\s+of\s+\d+\s*\)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        // "Dune, Part 2", "…, Disc 4", "…, Vol. 3": a numbered part — a fragment unless the library title states a volume too
        // (then the numbers must agree, see VolumesDisagree).
        private static readonly Regex NumberedPart = new(@",\s*(part|vol\.?|volume|disc)\s*(" + TitleNormalizer.NumberWords + @")\b\s*$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly string[] DerivativeMarkers =
        {
            "summary", "analysis", "study guide", "workbook", "sparknotes", "spark notes", "cliffsnotes", "cliffs notes", "guide to", "companion to", "lessons from", "conversation starters", "sidekick",
            "literature guide", "trivia", "illustrated classics",
            "box set", "boxed set", "boxset", "collection", "complete set", "omnibus", "trilogy", "series", "books 1", "bundle", "anthology",
        };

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

            // Markers hide inside parentheses too — "(Spark Notes Literature Guide)", "(Illustrated Classics)" — which the
            // normaliser otherwise drops, so look at the title with its brackets opened.
            var key = TitleNormalizer.Normalize(candidate.Title.Replace('(', ' ').Replace(')', ' ').Replace('[', ' ').Replace(']', ' '));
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

        /// <summary>True when both titles state a volume and they differ ("Vol. 3" vs "Vol. 1").</summary>
        /// <param name="libraryVolume">The library title's volume, or null.</param>
        /// <param name="candidateTitle">The hit's raw title.</param>
        /// <returns>True to refuse the hit.</returns>
        public static bool VolumesDisagree(int? libraryVolume, string candidateTitle)
        {
            var candidateVolume = VolumeNumbers.Of(candidateTitle);
            return libraryVolume != null && candidateVolume != null && libraryVolume != candidateVolume;
        }
    }
}
