namespace Jellyfin.Plugin.CadenceConfig.Scores
{
    /// <summary>One line of <c>GET /Cadence/Books/Scores</c>: a part item id and the score of the book it belongs to.</summary>
    public sealed class BookScoreEntry
    {
        /// <summary>Gets or sets the Jellyfin item id (N format) of one part of the book.</summary>
        public string ItemId { get; set; } = string.Empty;

        /// <summary>Gets or sets the average community rating, 0–5.</summary>
        public double Rating { get; set; }

        /// <summary>Gets or sets how many ratings the average rests on.</summary>
        public int Count { get; set; }

        /// <summary>Gets or sets the source on the wire: <c>hardcover</c> or <c>openlibrary</c>.</summary>
        public string Source { get; set; } = string.Empty;

        /// <summary>Gets or sets the book's page on the source's site (the client links the source name to it).</summary>
        public string Url { get; set; } = string.Empty;

        /// <summary>Gets or sets the series the source files the book under, or null.</summary>
        public string? SeriesName { get; set; }

        /// <summary>Gets or sets the book's position in that series (decimals allowed, e.g. 2.5), or null.</summary>
        public double? SeriesPosition { get; set; }
    }
}
