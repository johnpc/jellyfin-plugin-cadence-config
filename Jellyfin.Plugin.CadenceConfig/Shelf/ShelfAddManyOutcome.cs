namespace Jellyfin.Plugin.CadenceConfig.Shelf
{
    /// <summary>What happened to a batch add (the client's one-time seeding of a shelf).</summary>
    public enum ShelfAddManyOutcome
    {
        /// <summary>Every id not yet shelved was added in one write (possibly none); the whole shelf is returned.</summary>
        Saved,

        /// <summary>At least one id was not a Jellyfin item id (a GUID); nothing was written.</summary>
        InvalidItem,

        /// <summary>More than <see cref="BookShelfService.MaxBatch"/> ids were sent; nothing was written.</summary>
        TooMany,
    }
}
