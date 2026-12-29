using System;

namespace Jellyfin.Plugin.CadenceConfig.Api
{
    /// <summary>The caller's whole bookshelf.</summary>
    public sealed class BookShelfResult
    {
        /// <summary>Gets or sets the books on the caller's shelf, most recently added first.</summary>
        public ShelfEntryResult[] Books { get; set; } = Array.Empty<ShelfEntryResult>();
    }
}
