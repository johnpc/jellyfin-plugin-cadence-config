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

        /// <summary>Gets or sets the edition's source (<c>mam</c>/<c>usenet</c>); older clients omit it and the link decides.</summary>
        public string? Source { get; set; }

        /// <summary>Gets or sets the raw Usenet release name, when the edition had one.</summary>
        public string? ReleaseTitle { get; set; }
    }
}
