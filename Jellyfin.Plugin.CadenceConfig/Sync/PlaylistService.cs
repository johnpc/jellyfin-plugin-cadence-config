namespace Jellyfin.Plugin.CadenceConfig.Sync
{
    /// <summary>Which streaming service a playlist reference belongs to — the <c>source</c> label of an import.</summary>
    public enum PlaylistService
    {
        /// <summary>A numeric Deezer playlist id or deezer.com link.</summary>
        Deezer,

        /// <summary>A <c>pl.</c> Apple Music id or music.apple.com link.</summary>
        AppleMusic,
    }
}
