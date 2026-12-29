namespace Jellyfin.Plugin.CadenceConfig.Discover
{
    /// <summary>What Lidarr says about an artist — or that it could not be asked.</summary>
    public enum LidarrTracking
    {
        /// <summary>Lidarr is not configured or did not answer; nothing can be reported as being added.</summary>
        Unavailable,

        /// <summary>Lidarr answered and does not track the artist.</summary>
        NotTracked,

        /// <summary>Lidarr tracks the artist (name match, case- and diacritics-insensitive).</summary>
        Tracked,
    }
}
