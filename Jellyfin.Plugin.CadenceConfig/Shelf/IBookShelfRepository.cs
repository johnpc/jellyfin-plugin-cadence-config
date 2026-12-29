namespace Jellyfin.Plugin.CadenceConfig.Shelf
{
    /// <summary>
    /// Where the shelf list lives. The service does every read-modify-write under its own lock, so an
    /// implementation only has to load and save the whole list atomically.
    /// </summary>
    public interface IBookShelfRepository
    {
        /// <summary>Every stored shelf entry (empty when nothing has been stored yet).</summary>
        /// <returns>The entries.</returns>
        ShelfEntry[] Load();

        /// <summary>Replaces every stored shelf entry.</summary>
        /// <param name="entries">The complete list to persist.</param>
        void Save(ShelfEntry[] entries);
    }
}
