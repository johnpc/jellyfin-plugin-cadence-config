namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>What Discover books reads from the Jellyfin side: the audiobooks Cadence has. Plumbing implements it; the service decides with it.</summary>
    public interface IAudiobookLibrary
    {
        /// <summary>Every AudioBook item Cadence has, indexed (cached for a few minutes).</summary>
        /// <returns>The snapshot.</returns>
        AudiobookSnapshot Snapshot();
    }
}
