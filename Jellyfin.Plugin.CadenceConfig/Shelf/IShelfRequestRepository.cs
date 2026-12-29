namespace Jellyfin.Plugin.CadenceConfig.Shelf
{
    /// <summary>
    /// Where the pending shelf requests live. The service does every read-modify-write under its own
    /// lock, so an implementation only has to load and save the whole list atomically.
    /// </summary>
    public interface IShelfRequestRepository
    {
        /// <summary>Every stored request (empty when nothing has been stored yet).</summary>
        /// <returns>The requests.</returns>
        ShelfRequest[] Load();

        /// <summary>Replaces every stored request.</summary>
        /// <param name="requests">The complete list to persist.</param>
        void Save(ShelfRequest[] requests);
    }
}
