using System;
using System.Collections.Generic;
using System.Linq;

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
    /// Kristin Hannah"; for the looser rules the hit's first-listed author must be ours), the hit needs at least
    /// <see cref="MinCount"/> rating, volume numbers must agree when both
    /// state one, and hits that read as commentary, collections, compilations or split editions are refused.
    /// The highest title score decides which WORK matches; among the catalogue's records of that same work (one title
    /// is the other's head, a subtitle-only difference) the record with the most ratings carries the score.
    /// </summary>
    public static class ScoreMatcher
    {
        /// <summary>A hit needs at least this many ratings. One is enough — a single reader's score is thin, but the owner
        /// would rather see it than nothing; every other safety rule (author, knock-offs, fragments, series pages,
        /// compilations) still applies, and a record with NO ratings never scores.</summary>
        public const int MinCount = 1;

        /// <summary>A record with fewer ratings than this is thin: it must list our author FIRST whatever its title says (a
        /// one-reader "Fahrenheit 451" by "SparkNotes; Ray Bradbury" is a study guide), and the resolver keeps searching past
        /// it for a better-rated record of the same work.</summary>
        public const int ThinCount = 10;

        /// <summary>Bumped whenever the matching rules change. A stored miss or error made by an OLDER matcher is re-evaluated on
        /// the next refresh instead of waiting out its TTL, so a plugin update that learns new title shapes takes effect at once.</summary>
        public const int Version = 4;

        private const double Exact = 1.0;
        private const double LooseExact = 0.95;
        private const double TailExact = 0.9;
        private const double HeadExact = 0.85;
        private const double Swapped = 0.85;
        private const double Prefix = 0.8;
        private const double SharedHead = 0.8;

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
            var acceptable = new List<(ScoreCandidate Candidate, double Score)>();
            foreach (var candidate in candidates)
            {
                var score = TitleScore(keys, candidate);
                var agrees = surnames.Count == 0 ? AuthorlessAgrees(keys, candidate, ref score) : AuthorAgrees(surnames, candidate, score);
                if (score >= Prefix && Rated(candidate) && agrees && !HitFilters.IsDerivative(keys.Full, surnames, candidate)
                    && !HitFilters.IsFragment(libraryTitle, candidate.Title) && !HitFilters.VolumesDisagree(libraryVolume, candidate.Title))
                {
                    acceptable.Add((candidate, score));
                }
            }

            if (acceptable.Count == 0)
            {
                return null;
            }

            // The best title fit decides WHICH work; among records of that same work (one title is the other's head —
            // "I Can't Make This Up" / "I Can't Make This Up: Life Lessons") the one most readers rated carries the score.
            var best = acceptable.OrderByDescending(a => a.Score).ThenByDescending(a => a.Candidate.Count).First().Candidate;
            return acceptable.Where(a => SameWork(best, a.Candidate)).OrderByDescending(a => a.Candidate.Count).First().Candidate;
        }

        /// <summary>True when two hits are the same work under two titles: equal normalised titles, or one title is the other's head
        /// before a subtitle separator — unless the catalogue numbers them differently in a series. Different works that merely
        /// share a head ("Dune" / "Dune: House Atreides") never both reach this point — the shorter head is not substantial, or
        /// the author differs.</summary>
        /// <param name="a">One hit.</param>
        /// <param name="b">Another hit.</param>
        /// <returns>True when they are the same work.</returns>
        public static bool SameWork(ScoreCandidate a, ScoreCandidate b)
        {
            // Two numbered entries of a series are two books, however their titles nest ("Fablehaven" #1, "Fablehaven: Rise of
            // the Evening Star" #2).
            if (a.SeriesPosition != null && b.SeriesPosition != null && a.SeriesPosition != b.SeriesPosition)
            {
                return false;
            }

            var na = TitleNormalizer.Normalize(a.Title);
            var nb = TitleNormalizer.Normalize(b.Title);
            if (na == nb)
            {
                return true;
            }

            var headA = TitleNormalizer.CandidateHead(a.Title);
            var headB = TitleNormalizer.CandidateHead(b.Title);
            return (headA.Length > 0 && headA == nb) || (headB.Length > 0 && headB == na);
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

            // "Guns, Germs and Steel: The Fate of Human Societies" vs "Guns, Germs, and Steel: The Fates of Human Societies",
            // "The 4-Hour Workweek: Escape 9-5 …" vs "The 4-Hour Work Week: Escape the 9-5 …": the same title spelt with
            // a plural, a split compound or a dropped article. Loose equality of the WHOLE title only.
            if (LooseTitle.Of(key) == LooseTitle.Of(keys.Full))
            {
                return LooseExact;
            }

            // "You're It!" is a complete title: a hit that starts with it and goes on ("You're It! On Hiding, Seeking, and
            // Being Found") carries a subtitle after the exclamation, whatever separator follows.
            if (keys.Exclaims && key.StartsWith(keys.Full + " ", StringComparison.Ordinal))
            {
                return Prefix;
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

            // "Title: Subtitle" on both sides (or the hit is just the title) — ONLY when the catalogue says the hit is standalone
            // (no series, not a compilation). A blurb tail on the library side is not enough: "Mistborn: Anniversary Edition"
            // must not take "Mistborn: Secret History", and "The Wheel of Time: The Eye of the World" never a sibling or the series page.
            if (headSubstantial && (key == keys.Head || candidateHead == keys.Head) && candidate.KnownStandalone)
            {
                return SharedHead;
            }

            return 0;
        }

        private static bool Rated(ScoreCandidate c) => c.Rating is > 0 && c.Count >= MinCount;

        /// <summary>Any library author among the hit's authors — and the hit's FIRST-listed author must be ours for the looser
        /// title rules (a longer hit, a shared head, a loose spelling) and for any THIN record (fewer than <see cref="ThinCount"/>
        /// ratings): "Blade Runner: A Story of the Future" lists Les Martin first and Philip K. Dick as the source; a one-reader
        /// "Fahrenheit 451" by "SparkNotes; Ray Bradbury" is a study guide wearing the title.</summary>
        private static bool AuthorAgrees(IReadOnlyList<string> surnames, ScoreCandidate candidate, double titleScore)
        {
            var tokens = candidate.Authors.SelectMany(a => TitleNormalizer.Normalize(a).Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToHashSet(StringComparer.Ordinal);
            if (!surnames.Any(tokens.Contains))
            {
                return false;
            }

            if (titleScore >= TailExact && candidate.Count >= ThinCount)
            {
                return true;
            }

            var primary = candidate.Authors.Count == 0 ? string.Empty : TitleNormalizer.Normalize(candidate.Authors[0]);
            return surnames.Any(sn => primary.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains(sn, StringComparer.Ordinal));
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
