namespace Jellyfin.Plugin.CadenceConfig.Api
{
    /// <summary>The body of a rating write.</summary>
    public sealed class BookRatingRequest
    {
        /// <summary>Gets or sets the stars, 1–5.</summary>
        public int Rating { get; set; }
    }
}
