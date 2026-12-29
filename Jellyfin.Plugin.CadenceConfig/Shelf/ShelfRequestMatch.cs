namespace Jellyfin.Plugin.CadenceConfig.Shelf
{
    /// <summary>A pending request whose book the audiobook library now has: the request and the item that answers it.</summary>
    public sealed class ShelfRequestMatch
    {
        /// <summary>Initializes a new instance of the <see cref="ShelfRequestMatch"/> class.</summary>
        /// <param name="request">The request.</param>
        /// <param name="itemId">The Jellyfin item id of the book's first part, as the library snapshot carries it.</param>
        public ShelfRequestMatch(ShelfRequest request, string itemId)
        {
            Request = request;
            ItemId = itemId;
        }

        /// <summary>Gets the request that was answered.</summary>
        public ShelfRequest Request { get; }

        /// <summary>Gets the item that goes on the shelf for it.</summary>
        public string ItemId { get; }
    }
}
