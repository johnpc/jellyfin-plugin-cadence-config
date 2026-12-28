using System;
using System.Collections.Generic;
using System.Linq;

namespace Jellyfin.Plugin.CadenceConfig.Scores
{
    /// <summary>The dashboard's view of the score cache: <c>GET /Cadence/Books/Scores/Status</c> (admins only).</summary>
    public sealed class ScoreStatusResult
    {
        /// <summary>Gets or sets when the last run finished, or null when none has.</summary>
        public DateTimeOffset? LastRun { get; set; }

        /// <summary>Gets or sets a value indicating whether a run is in progress right now.</summary>
        public bool Running { get; set; }

        /// <summary>Gets or sets a value indicating whether a Hardcover token is set (never the token).</summary>
        public bool HardcoverConfigured { get; set; }

        /// <summary>Gets or sets how many books have a score.</summary>
        public int Matched { get; set; }

        /// <summary>Gets or sets how many of the matched scores came from Hardcover.</summary>
        public int FromHardcover { get; set; }

        /// <summary>Gets or sets the titles no provider could match, A–Z.</summary>
        public IReadOnlyList<string> Unmatched { get; set; } = Array.Empty<string>();

        /// <summary>Gets or sets the books whose last lookup failed, A–Z, each as "Title — Provider: reason" so a bad token or an outage is visible.</summary>
        public IReadOnlyList<string> Errors { get; set; } = Array.Empty<string>();

        /// <summary>Builds the status from the stored verdicts.</summary>
        /// <param name="books">The stored verdicts.</param>
        /// <param name="lastRun">When the last run finished.</param>
        /// <param name="running">Whether a run is in progress.</param>
        /// <param name="hardcoverConfigured">Whether a Hardcover token is set.</param>
        /// <returns>The status.</returns>
        public static ScoreStatusResult From(IReadOnlyList<BookScore> books, DateTimeOffset? lastRun, bool running, bool hardcoverConfigured)
        {
            static IReadOnlyList<string> Titles(IEnumerable<BookScore> list) =>
                list.Select(b => b.Title).OrderBy(t => t, StringComparer.OrdinalIgnoreCase).ToList();

            return new ScoreStatusResult
            {
                LastRun = lastRun,
                Running = running,
                HardcoverConfigured = hardcoverConfigured,
                Matched = books.Count(b => b.State == MatchState.Matched),
                FromHardcover = books.Count(b => b.State == MatchState.Matched && b.Source == ScoreSource.Hardcover),
                Unmatched = Titles(books.Where(b => b.State == MatchState.Unmatched)),
                Errors = books.Where(b => b.State == MatchState.Error).OrderBy(b => b.Title, StringComparer.OrdinalIgnoreCase)
                    .Select(b => string.IsNullOrEmpty(b.LastError) ? b.Title : $"{b.Title} — {b.LastError}").ToList(),
            };
        }
    }
}
