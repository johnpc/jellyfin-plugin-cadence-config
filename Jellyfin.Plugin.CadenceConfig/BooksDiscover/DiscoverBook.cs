using System;
using System.Collections.Generic;
using Jellyfin.Plugin.CadenceConfig.Discover;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>A catalog book (Hardcover or Open Library), decorated with where its audiobook stands on Cadence.</summary>
    public class DiscoverBook
    {
        /// <summary>Gets or sets which catalog the book came from.</summary>
        public BookSource Source { get; set; }

        /// <summary>Gets or sets the key the detail route takes verbatim: <c>hc:&lt;id&gt;</c> or <c>ol:&lt;workKey&gt;</c>.</summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the first author's name, or null when the catalog lists none.</summary>
        public string? Author { get; set; }

        /// <summary>Gets or sets the cover URL, or null when the book has no cover.</summary>
        public string? Cover { get; set; }

        /// <summary>Gets or sets the publication year, or null when unknown.</summary>
        public int? Year { get; set; }

        /// <summary>Gets or sets the release date as <c>yyyy-MM-dd</c>, or null when the catalog gives no full date.</summary>
        public string? ReleaseDate { get; set; }

        /// <summary>Gets or sets how many readers have it (Hardcover's <c>users_count</c>), or null.</summary>
        public int? Readers { get; set; }

        /// <summary>Gets or sets the average rating 0–5, or null.</summary>
        public double? Rating { get; set; }

        /// <summary>Gets or sets how many ratings, or null.</summary>
        public int? RatingsCount { get; set; }

        /// <summary>Gets or sets whether an audiobook edition exists at all — false means there is nothing to grab; null means unknown.</summary>
        public bool? HasAudiobook { get; set; }

        /// <summary>Gets or sets the audiobook's running time in seconds, or null when the source doesn't know it.</summary>
        public int? AudioSeconds { get; set; }

        /// <summary>Gets or sets up to three genre names (empty when the catalog has none).</summary>
        public IReadOnlyList<string> Genres { get; set; } = Array.Empty<string>();

        /// <summary>Gets or sets the catalog's own page for the book, or null.</summary>
        public string? Url { get; set; }

        /// <summary>Gets or sets where the audiobook stands on Cadence.</summary>
        public Availability Availability { get; set; }

        /// <summary>Gets or sets the Jellyfin AudioBook item id (first part) when on Cadence, else null.</summary>
        public string? JellyfinItemId { get; set; }
    }
}
