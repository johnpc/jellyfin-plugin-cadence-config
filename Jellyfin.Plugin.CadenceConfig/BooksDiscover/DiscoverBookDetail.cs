namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary><c>GET /Cadence/Books/Discover/Book/{key}</c>: a <see cref="DiscoverBook"/> plus its description, for the detail page.</summary>
    public sealed class DiscoverBookDetail : DiscoverBook
    {
        /// <summary>Gets or sets the work's description, or null when Open Library has none.</summary>
        public string? Description { get; set; }
    }
}
