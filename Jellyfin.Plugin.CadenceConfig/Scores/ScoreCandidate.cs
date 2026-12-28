using System.Collections.Generic;

namespace Jellyfin.Plugin.CadenceConfig.Scores
{
    /// <summary>One hit a provider returned for a title/author search, before matching.</summary>
    /// <param name="Title">The hit's title.</param>
    /// <param name="Authors">The hit's author names (may be empty).</param>
    /// <param name="Rating">The average rating on a 0–5 scale, or null when the provider has none.</param>
    /// <param name="Count">How many ratings the average rests on.</param>
    /// <param name="Url">The hit's page on the provider's site.</param>
    /// <param name="SeriesName">The series the catalogue files the book under, or null (Open Library has none).</param>
    /// <param name="SeriesPosition">The book's place in that series (decimals allowed, e.g. 2.5), or null when unknown.</param>
    /// <param name="IsCompilation">True when the catalogue flags the hit as a compilation / box set; null when the catalogue has no such flag.</param>
    /// <param name="HasSeriesInfo">True when the catalogue reports series membership at all (Hardcover), so a null <paramref name="SeriesName"/> means "standalone"; false when unknown (Open Library).</param>
    public sealed record ScoreCandidate(string Title, IReadOnlyList<string> Authors, double? Rating, int Count, string Url, string? SeriesName = null, double? SeriesPosition = null, bool? IsCompilation = null, bool HasSeriesInfo = false)
    {
        /// <summary>Gets a value indicating whether the catalogue knows this hit is a standalone work: not a compilation, no series. Only Hardcover can say so.</summary>
        public bool KnownStandalone => HasSeriesInfo && SeriesName == null && IsCompilation == false;
    }
}
