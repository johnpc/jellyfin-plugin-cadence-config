namespace Jellyfin.Plugin.CadenceConfig.Bookmarks
{
    /// <summary>
    /// Where the bookmark list lives. The service does every read-modify-write under its own lock, so
    /// an implementation only has to load and save the whole list atomically.
    /// </summary>
    public interface IBookBookmarkRepository
    {
        /// <summary>Every stored bookmark (empty when nothing has been stored yet).</summary>
        /// <returns>The bookmarks.</returns>
        BookBookmark[] Load();

        /// <summary>Replaces every stored bookmark.</summary>
        /// <param name="bookmarks">The complete list to persist.</param>
        void Save(BookBookmark[] bookmarks);
    }
}
