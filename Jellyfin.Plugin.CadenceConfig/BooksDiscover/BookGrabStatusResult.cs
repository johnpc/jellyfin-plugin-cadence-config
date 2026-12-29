namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary><c>GET /Cadence/Books/Discover/Status</c>: whether a book can be added right now, in words the client shows.</summary>
    public sealed class BookGrabStatusResult
    {
        /// <summary>Gets or sets the state.</summary>
        public BookGrabState State { get; set; }

        /// <summary>Gets or sets the one-line explanation.</summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>Gets or sets what to do about it, or null.</summary>
        public string? Hint { get; set; }
    }
}
