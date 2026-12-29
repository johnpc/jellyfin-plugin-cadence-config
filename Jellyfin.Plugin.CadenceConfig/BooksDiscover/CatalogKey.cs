using System;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>The <c>hc:&lt;id&gt;</c> / <c>ol:&lt;workKey&gt;</c> keys Discover books hands out and takes back on the detail route. Pure.</summary>
    public static class CatalogKey
    {
        private const string HardcoverPrefix = "hc:";
        private const string OpenLibraryPrefix = "ol:";

        /// <summary>The key for a source id.</summary>
        /// <param name="source">The source.</param>
        /// <param name="id">The source's id.</param>
        /// <returns>The prefixed key.</returns>
        public static string Of(BookSource source, string id) =>
            (source == BookSource.Hardcover ? HardcoverPrefix : OpenLibraryPrefix) + id;

        /// <summary>The numeric Hardcover id in a key, or null for an Open Library key or a malformed one.</summary>
        /// <param name="key">The key as the client sent it.</param>
        /// <returns>The Hardcover id, or null.</returns>
        public static long? HardcoverId(string? key) =>
            Split(key) is { Source: BookSource.Hardcover } split
            && long.TryParse(split.Id, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var id)
                ? id
                : null;

        /// <summary>Splits a key into its source and id; null for an unknown prefix or an empty id.</summary>
        /// <param name="key">The key as the client sent it.</param>
        /// <returns>The source and id, or null.</returns>
        public static (BookSource Source, string Id)? Split(string? key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return null;
            }

            if (key.StartsWith(HardcoverPrefix, StringComparison.Ordinal))
            {
                return Tail(BookSource.Hardcover, key[HardcoverPrefix.Length..]);
            }

            return key.StartsWith(OpenLibraryPrefix, StringComparison.Ordinal) ? Tail(BookSource.OpenLibrary, key[OpenLibraryPrefix.Length..]) : null;
        }

        private static (BookSource, string)? Tail(BookSource source, string id) => id.Length == 0 ? null : (source, id);
    }
}
