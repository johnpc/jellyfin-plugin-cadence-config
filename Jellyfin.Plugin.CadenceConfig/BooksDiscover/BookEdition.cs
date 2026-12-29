namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>One audiobook edition BookGrab can fetch — named by narrator and format so the user knows what they get.</summary>
    public sealed class BookEdition
    {
        /// <summary>Gets or sets BookGrab's id for the listing.</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the listed title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the listed author.</summary>
        public string Author { get; set; } = string.Empty;

        /// <summary>Gets or sets the narrator, or null when the listing names none.</summary>
        public string? Narrator { get; set; }

        /// <summary>Gets or sets the file format as listed (e.g. <c>m4b</c>, <c>mp3</c>).</summary>
        public string Format { get; set; } = string.Empty;

        /// <summary>Gets or sets the running time as listed, or null.</summary>
        public string? Length { get; set; }

        /// <summary>Gets or sets the download size as listed, or null.</summary>
        public string? Size { get; set; }

        /// <summary>Gets or sets the seeder count.</summary>
        public int Seeders { get; set; }

        /// <summary>Gets or sets the torrent link to hand back to <c>POST …/Grab</c>.</summary>
        public string TorrentLink { get; set; } = string.Empty;

        /// <summary>Gets or sets where BookGrab found it: <c>mam</c> (torrent) or <c>usenet</c> (NZB).</summary>
        public string Source { get; set; } = GrabSource.Mam;

        /// <summary>Gets or sets the raw Usenet release name, or null for a MAM listing.</summary>
        public string? ReleaseTitle { get; set; }
    }
}
