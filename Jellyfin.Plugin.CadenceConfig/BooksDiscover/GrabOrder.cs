namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>What BookGrab needs to fetch one audiobook edition (<c>POST /api/grab</c>, BookGrab ≥ 2026-12-29).</summary>
    /// <param name="DownloadUrl">The MAM torrent link or Prowlarr NZB link.</param>
    /// <param name="Source"><c>mam</c> or <c>usenet</c>.</param>
    /// <param name="Title">The book's title (Usenet assembly names the m4b after it).</param>
    /// <param name="Author">The book's author, or null.</param>
    /// <param name="ReleaseTitle">The raw Usenet release name, or null.</param>
    public sealed record GrabOrder(string DownloadUrl, string Source, string Title, string? Author, string? ReleaseTitle);
}
