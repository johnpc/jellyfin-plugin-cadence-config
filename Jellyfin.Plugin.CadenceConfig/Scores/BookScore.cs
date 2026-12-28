using System;
using System.Collections.Generic;

namespace Jellyfin.Plugin.CadenceConfig.Scores
{
    /// <summary>
    /// The stored verdict for one book (one Jellyfin audiobook, possibly many part files). Persisted as JSON
    /// by <see cref="BookScoreStore"/>; plain settable properties so System.Text.Json round-trips it.
    /// </summary>
    public sealed class BookScore
    {
        /// <summary>Gets or sets the book's key: its anchor (first part) item id, N format.</summary>
        public string BookKey { get; set; } = string.Empty;

        /// <summary>Gets or sets every part's item id (the client looks a score up by any of them).</summary>
        public IReadOnlyList<string> PartIds { get; set; } = Array.Empty<string>();

        /// <summary>Gets or sets the title the search used (for the dashboard's unmatched list).</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the author the search used, or empty.</summary>
        public string Author { get; set; } = string.Empty;

        /// <summary>Gets or sets the verdict.</summary>
        public MatchState State { get; set; }

        /// <summary>Gets or sets the provider the score came from (meaningful only when matched).</summary>
        public ScoreSource? Source { get; set; }

        /// <summary>Gets or sets the average rating, 0–5 (matched only).</summary>
        public double Rating { get; set; }

        /// <summary>Gets or sets the number of ratings behind the average (matched only).</summary>
        public int Count { get; set; }

        /// <summary>Gets or sets the matched book's page on the provider's site (matched only).</summary>
        public string Url { get; set; } = string.Empty;

        /// <summary>Gets or sets the series the source files the book under, or null (matched only; Open Library has none).</summary>
        public string? SeriesName { get; set; }

        /// <summary>Gets or sets the book's position in that series (decimals allowed), or null.</summary>
        public double? SeriesPosition { get; set; }

        /// <summary>Gets or sets the last provider failure for this book ("Hardcover returned 401"), so a bad token is diagnosable from the dashboard; null when none.</summary>
        public string? LastError { get; set; }

        /// <summary>Gets or sets the <see cref="ScoreMatcher.Version"/> that produced this verdict (0 for files written before versions existed).</summary>
        public int MatcherVersion { get; set; }

        /// <summary>Gets or sets when this verdict was reached (UTC).</summary>
        public DateTimeOffset FetchedAt { get; set; }
    }
}
