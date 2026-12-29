using System;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>
    /// BookGrab's two sources and how a grab names its own: a listing says <c>source</c>; a request from a
    /// client that predates Usenet says nothing, so the link decides (a MyAnonamouse link is a torrent,
    /// anything else is an NZB). Pure.
    /// </summary>
    public static class GrabSource
    {
        /// <summary>MyAnonamouse — a torrent handed to Transmission.</summary>
        public const string Mam = "mam";

        /// <summary>A Usenet indexer via Prowlarr — an NZB handed to SABnzbd.</summary>
        public const string Usenet = "usenet";

        /// <summary>The source to send BookGrab: the stated one when valid, else inferred from the link.</summary>
        /// <param name="stated">What the listing or request said, if anything.</param>
        /// <param name="link">The download link.</param>
        /// <returns><c>mam</c> or <c>usenet</c>.</returns>
        public static string Normalize(string? stated, string? link)
        {
            if (string.Equals(stated, Usenet, StringComparison.OrdinalIgnoreCase))
            {
                return Usenet;
            }

            if (string.Equals(stated, Mam, StringComparison.OrdinalIgnoreCase))
            {
                return Mam;
            }

            return link != null && link.Contains("myanonamouse", StringComparison.OrdinalIgnoreCase) ? Mam : Usenet;
        }
    }
}
