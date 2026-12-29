namespace Jellyfin.Plugin.CadenceConfig.Shelf
{
    /// <summary>What happened when one book was added to a shelf.</summary>
    public enum ShelfAddOutcome
    {
        /// <summary>The book was not on the shelf and is now, stamped with the current time.</summary>
        Added,

        /// <summary>The book was already on the shelf; the existing entry (and its <c>AddedAt</c>) is returned unchanged.</summary>
        AlreadyOnShelf,

        /// <summary>The item id was not a Jellyfin item id (a GUID).</summary>
        InvalidItem,
    }
}
