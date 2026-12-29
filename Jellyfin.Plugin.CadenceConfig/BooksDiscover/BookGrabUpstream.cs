using System;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>Builds the BookGrab URLs the plugin calls (<c>/api/status</c>, <c>/api/search</c>, <c>/api/grab</c>) from the configured base URL. Pure.</summary>
    public static class BookGrabUpstream
    {
        /// <summary>How long a status probe may take — it sits in front of every page load, so it must fail fast.</summary>
        public static readonly TimeSpan StatusTimeout = TimeSpan.FromSeconds(5);

        /// <summary>Whether the configured base URL is an absolute http(s) URL — anything else is never called.</summary>
        /// <param name="baseUrl">The configured BookGrab URL.</param>
        /// <returns>True when usable.</returns>
        public static bool IsValidBaseUrl(string? baseUrl) =>
            !string.IsNullOrWhiteSpace(baseUrl)
            && Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

        /// <summary>The status URL.</summary>
        /// <param name="baseUrl">The configured BookGrab URL (trailing slash tolerated).</param>
        /// <returns>The URL.</returns>
        public static Uri StatusUrl(string baseUrl) => new($"{baseUrl.TrimEnd('/')}/api/status");

        /// <summary>The audiobook search URL for a query: English, sorted by seeders.</summary>
        /// <param name="baseUrl">The configured BookGrab URL (trailing slash tolerated).</param>
        /// <param name="query">The search text.</param>
        /// <returns>The URL.</returns>
        public static Uri SearchUrl(string baseUrl, string query) =>
            new($"{baseUrl.TrimEnd('/')}/api/search?q={Uri.EscapeDataString(query)}&category=audiobook&lang=en&sort=seeds");

        /// <summary>The grab URL.</summary>
        /// <param name="baseUrl">The configured BookGrab URL (trailing slash tolerated).</param>
        /// <returns>The URL.</returns>
        public static Uri GrabUrl(string baseUrl) => new($"{baseUrl.TrimEnd('/')}/api/grab");
    }
}
