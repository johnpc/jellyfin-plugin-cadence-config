using System;

namespace Jellyfin.Plugin.CadenceConfig.Api
{
    /// <summary>The body of a batch shelf add: the items to make sure are on the caller's shelf.</summary>
    public sealed class ShelfAddManyRequest
    {
        /// <summary>Gets or sets the item ids (32-hex or dashed), at most <see cref="Shelf.BookShelfService.MaxBatch"/>.</summary>
        public string[] ItemIds { get; set; } = Array.Empty<string>();
    }
}
