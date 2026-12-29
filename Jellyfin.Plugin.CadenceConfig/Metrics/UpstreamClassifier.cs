using System;
using Jellyfin.Plugin.CadenceConfig.Configuration;

namespace Jellyfin.Plugin.CadenceConfig.Metrics
{
    /// <summary>
    /// Names the dependency behind a request URL. Self-hosted services (Lidarr, BookGrab, Storyteller,
    /// Music Grabber) are recognised by the authority (host + port) of their configured URL — two of
    /// them may share one LAN host; public APIs by their well-known domain. Pure.
    /// </summary>
    public static class UpstreamClassifier
    {
        /// <summary>Classifies a request URL.</summary>
        /// <param name="uri">The request URL, or null.</param>
        /// <param name="config">The plugin configuration holding the self-hosted URLs.</param>
        /// <returns>The dependency.</returns>
        public static UpstreamDependency Classify(Uri? uri, PluginConfiguration config)
        {
            ArgumentNullException.ThrowIfNull(config);
            if (uri == null || !uri.IsAbsoluteUri)
            {
                return UpstreamDependency.Other;
            }

            return Configured(uri, config) ?? WellKnown(uri.Host);
        }

        /// <summary>The label value for a dependency (<c>bookgrab</c>, <c>openlibrary</c>, …).</summary>
        /// <param name="dependency">The dependency.</param>
        /// <returns>The lowercase label.</returns>
        public static string Label(UpstreamDependency dependency) => MetricLabels.Lower(dependency);

        private static UpstreamDependency? Configured(Uri uri, PluginConfiguration config)
        {
            if (SameAuthority(uri, config.LidarrUrl))
            {
                return UpstreamDependency.Lidarr;
            }

            if (SameAuthority(uri, config.BookGrabUrl))
            {
                return UpstreamDependency.BookGrab;
            }

            if (SameAuthority(uri, config.StorytellerUrl))
            {
                return UpstreamDependency.Storyteller;
            }

            return SameAuthority(uri, config.MusicGrabberUrl) ? UpstreamDependency.MusicGrabber : null;
        }

        private static UpstreamDependency WellKnown(string host)
        {
            if (Under(host, "deezer.com"))
            {
                return UpstreamDependency.Deezer;
            }

            if (Under(host, "hardcover.app"))
            {
                return UpstreamDependency.Hardcover;
            }

            if (Under(host, "openlibrary.org"))
            {
                return UpstreamDependency.OpenLibrary;
            }

            return Under(host, "apple.com") ? UpstreamDependency.AppleMusic : UpstreamDependency.Other;
        }

        private static bool Under(string host, string domain) =>
            host.Equals(domain, StringComparison.OrdinalIgnoreCase)
            || host.EndsWith("." + domain, StringComparison.OrdinalIgnoreCase);

        private static bool SameAuthority(Uri uri, string? configured) =>
            !string.IsNullOrWhiteSpace(configured)
            && Uri.TryCreate(configured.Trim(), UriKind.Absolute, out var known)
            && string.Equals(known.Authority, uri.Authority, StringComparison.OrdinalIgnoreCase);
    }
}
