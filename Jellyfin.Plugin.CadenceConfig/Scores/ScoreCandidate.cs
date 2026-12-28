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
    public sealed record ScoreCandidate(string Title, IReadOnlyList<string> Authors, double? Rating, int Count, string Url, string? SeriesName = null, double? SeriesPosition = null);
}
