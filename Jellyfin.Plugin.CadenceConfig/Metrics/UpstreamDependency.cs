namespace Jellyfin.Plugin.CadenceConfig.Metrics
{
    /// <summary>Which service an outbound HTTP call went to — the <c>dependency</c> label, one value per member (lowercased).</summary>
    public enum UpstreamDependency
    {
        /// <summary>A host this plugin has no name for.</summary>
        Other,

        /// <summary>The configured Lidarr URL.</summary>
        Lidarr,

        /// <summary>api.deezer.com.</summary>
        Deezer,

        /// <summary>The configured BookGrab URL.</summary>
        BookGrab,

        /// <summary>api.hardcover.app.</summary>
        Hardcover,

        /// <summary>openlibrary.org.</summary>
        OpenLibrary,

        /// <summary>The configured Storyteller URL.</summary>
        Storyteller,

        /// <summary>api.music.apple.com.</summary>
        AppleMusic,

        /// <summary>The configured Music Grabber URL.</summary>
        MusicGrabber,
    }
}
