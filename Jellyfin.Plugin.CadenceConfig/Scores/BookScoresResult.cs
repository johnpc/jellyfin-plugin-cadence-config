using System;
using System.Collections.Generic;
using System.Linq;

namespace Jellyfin.Plugin.CadenceConfig.Scores
{
    /// <summary>The response of <c>GET /Cadence/Books/Scores</c>: every matched book, one entry per part. Aggregate data, same for every user.</summary>
    public sealed class BookScoresResult
    {
        /// <summary>Gets or sets when the last refresh run finished, or null.</summary>
        public DateTimeOffset? UpdatedAt { get; set; }

        /// <summary>Gets or sets the entries.</summary>
        public IReadOnlyList<BookScoreEntry> Scores { get; set; } = Array.Empty<BookScoreEntry>();

        /// <summary>The wire name of a source.</summary>
        /// <param name="source">The source.</param>
        /// <returns><c>hardcover</c> or <c>openlibrary</c>.</returns>
        public static string ToWire(ScoreSource source) => source == ScoreSource.Hardcover ? "hardcover" : "openlibrary";

        /// <summary>Builds the response from the stored verdicts: matched books only, expanded to their parts.</summary>
        /// <param name="books">The stored verdicts.</param>
        /// <param name="updatedAt">When the last run finished.</param>
        /// <returns>The response.</returns>
        public static BookScoresResult From(IEnumerable<BookScore> books, DateTimeOffset? updatedAt)
        {
            var entries = books
                .Where(b => b.State == MatchState.Matched && b.Source != null)
                .SelectMany(b => (b.PartIds.Count == 0 ? new[] { b.BookKey } : b.PartIds).Select(id => new BookScoreEntry
                {
                    ItemId = id,
                    Rating = Math.Round(b.Rating, 2),
                    Count = b.Count,
                    Source = ToWire(b.Source!.Value),
                    Url = b.Url,
                    SeriesName = b.SeriesName,
                    SeriesPosition = b.SeriesPosition,
                }))
                .ToList();
            return new BookScoresResult { UpdatedAt = updatedAt, Scores = entries };
        }
    }
}
