namespace Jellyfin.Plugin.CadenceConfig.Scores
{
    /// <summary>Where a community score came from. The client names the source next to every score (Hardcover's terms require it).</summary>
    public enum ScoreSource
    {
        /// <summary>Hardcover's average rating + ratings count (needs the admin's API token).</summary>
        Hardcover,

        /// <summary>Open Library's average rating + ratings count (no key; the fallback).</summary>
        OpenLibrary,
    }
}
