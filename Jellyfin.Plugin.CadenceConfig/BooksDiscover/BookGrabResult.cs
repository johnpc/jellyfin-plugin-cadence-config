namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary><c>POST /Cadence/Books/Discover/Grab</c> on success: what BookGrab said.</summary>
    public sealed class BookGrabResult
    {
        /// <summary>Gets or sets a value indicating whether the download was already queued before this call.</summary>
        public bool Duplicate { get; set; }

        /// <summary>Gets or sets BookGrab's message (e.g. "Added to Transmission").</summary>
        public string Message { get; set; } = string.Empty;
    }
}
