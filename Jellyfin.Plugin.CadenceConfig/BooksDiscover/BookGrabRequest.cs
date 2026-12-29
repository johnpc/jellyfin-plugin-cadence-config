namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary><c>POST /Cadence/Books/Discover/Grab</c> body: the edition to fetch and the book it is for.</summary>
    public sealed class BookGrabRequest
    {
        /// <summary>Gets or sets the edition's torrent link (from <see cref="BookEdition.TorrentLink"/>).</summary>
        public string TorrentLink { get; set; } = string.Empty;

        /// <summary>Gets or sets the book's title, remembered so the book reads as being added.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the book's author, or null.</summary>
        public string? Author { get; set; }
    }
}
