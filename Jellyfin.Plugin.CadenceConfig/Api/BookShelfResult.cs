using System;

namespace Jellyfin.Plugin.CadenceConfig.Api
{
    /// <summary>The caller's whole bookshelf, and what is still on its way to it.</summary>
    public sealed class BookShelfResult
    {
        /// <summary>Gets or sets the books on the caller's shelf, most recently added first.</summary>
        public ShelfEntryResult[] Books { get; set; } = Array.Empty<ShelfEntryResult>();

        /// <summary>Gets or sets the books the caller asked Cadence for that have not arrived yet, most recently requested first.</summary>
        public PendingRequestResult[] Pending { get; set; } = Array.Empty<PendingRequestResult>();
    }
}
