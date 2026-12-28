using System;

namespace Jellyfin.Plugin.CadenceConfig.Api
{
    /// <summary>Everything the caller has rated.</summary>
    public sealed class BookRatingsResult
    {
        /// <summary>Gets or sets the caller's ratings, most recent first.</summary>
        public BookRatingResult[] Ratings { get; set; } = Array.Empty<BookRatingResult>();
    }
}
