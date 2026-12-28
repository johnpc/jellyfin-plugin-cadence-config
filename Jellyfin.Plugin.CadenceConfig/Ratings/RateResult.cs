namespace Jellyfin.Plugin.CadenceConfig.Ratings
{
    /// <summary>The result of a rating write: the outcome, and the stored rating when saved.</summary>
    public sealed class RateResult
    {
        /// <summary>Initializes a new instance of the <see cref="RateResult"/> class.</summary>
        /// <param name="outcome">What happened.</param>
        /// <param name="rating">The stored rating (only for <see cref="RateOutcome.Saved"/>).</param>
        public RateResult(RateOutcome outcome, BookRating? rating)
        {
            Outcome = outcome;
            Rating = rating;
        }

        /// <summary>Gets what happened.</summary>
        public RateOutcome Outcome { get; }

        /// <summary>Gets the stored rating, or null when nothing was saved.</summary>
        public BookRating? Rating { get; }
    }
}
