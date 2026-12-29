namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>How <c>POST /Cadence/Books/Discover/Grab</c> ended.</summary>
    public enum GrabStatus
    {
        /// <summary>No BookGrab URL is configured — the endpoint does not exist for this server (404).</summary>
        NotConfigured,

        /// <summary>BookGrab queued the download (or already had it) and the book is now remembered as being added (200).</summary>
        Queued,

        /// <summary>BookGrab refused or could not be reached; its error envelope is passed through (502).</summary>
        Failed,
    }
}
