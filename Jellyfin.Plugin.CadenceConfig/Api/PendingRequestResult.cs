using Jellyfin.Plugin.CadenceConfig.Shelf;

namespace Jellyfin.Plugin.CadenceConfig.Api
{
    /// <summary>One book the caller asked Cadence for that is not on Cadence yet, as the client sees it.</summary>
    public sealed class PendingRequestResult
    {
        /// <summary>Gets or sets the book title as requested.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the author as requested, or null.</summary>
        public string? Author { get; set; }

        /// <summary>Gets or sets when the book was last requested, ISO-8601 UTC.</summary>
        public string RequestedAt { get; set; } = string.Empty;

        /// <summary>Maps a stored request to the wire shape.</summary>
        /// <param name="request">The stored request.</param>
        /// <returns>The DTO.</returns>
        public static PendingRequestResult From(ShelfRequest request)
        {
            return new PendingRequestResult
            {
                Title = request.Title,
                Author = request.Author,
                RequestedAt = request.RequestedAt.ToUniversalTime().ToString("o"),
            };
        }
    }
}
