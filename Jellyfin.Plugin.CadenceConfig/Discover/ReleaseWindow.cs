using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Jellyfin.Plugin.CadenceConfig.Deezer;

namespace Jellyfin.Plugin.CadenceConfig.Discover
{
    /// <summary>
    /// Which of an artist's releases count as new: dated within the last <see cref="Days"/> days (not
    /// in the future) and of a record type a listener cares about (album, EP, single — not a
    /// compilation or a re-release bundle). Also owns Deezer's date format. Pure.
    /// </summary>
    public static class ReleaseWindow
    {
        /// <summary>How far back a release still counts as new.</summary>
        public const int Days = 90;

        private const string DateFormat = "yyyy-MM-dd";

        private static readonly HashSet<string> Kinds = new(StringComparer.OrdinalIgnoreCase) { "album", "ep", "single" };

        /// <summary>The releases that are new as of today, newest first.</summary>
        /// <param name="albums">An artist's releases.</param>
        /// <param name="today">Today's date.</param>
        /// <returns>The new releases.</returns>
        public static IReadOnlyList<DeezerCatalogAlbum> Recent(IEnumerable<DeezerCatalogAlbum> albums, DateOnly today)
        {
            var oldest = today.AddDays(-Days);
            return albums
                .Select(a => (Album: a, Date: Parse(a.ReleaseDate)))
                .Where(x => x.Date is { } d && d >= oldest && d <= today && Kinds.Contains(x.Album.RecordType ?? string.Empty))
                .OrderByDescending(x => x.Date)
                .Select(x => x.Album)
                .ToList();
        }

        /// <summary>Sorts decorated albums newest first (undated last).</summary>
        /// <param name="albums">The albums.</param>
        /// <returns>The sorted list.</returns>
        public static IReadOnlyList<DiscoverAlbum> NewestFirst(IEnumerable<DiscoverAlbum> albums) =>
            albums.OrderByDescending(a => Parse(a.ReleaseDate) ?? DateOnly.MinValue).ToList();

        /// <summary>Deezer's date as a <see cref="DateOnly"/>; null for missing or placeholder dates ("0000-00-00").</summary>
        /// <param name="releaseDate">The date as Deezer writes it.</param>
        /// <returns>The date, or null.</returns>
        public static DateOnly? Parse(string? releaseDate) =>
            DateOnly.TryParseExact(releaseDate, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;

        /// <summary>The date as the wire wants it (<c>yyyy-MM-dd</c>), or null when unusable.</summary>
        /// <param name="releaseDate">The date as Deezer writes it.</param>
        /// <returns>The normalized date, or null.</returns>
        public static string? Normalize(string? releaseDate) =>
            Parse(releaseDate)?.ToString(DateFormat, CultureInfo.InvariantCulture);
    }
}
