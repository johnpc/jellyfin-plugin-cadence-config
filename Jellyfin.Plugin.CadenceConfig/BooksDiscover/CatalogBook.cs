using System;
using System.Collections.Generic;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>A book as a catalog (Hardcover or Open Library) describes it, before decoration. Fields the source lacks stay null.</summary>
    public sealed class CatalogBook
    {
        /// <summary>Gets or sets the source.</summary>
        public BookSource Source { get; set; }

        /// <summary>Gets or sets the key the detail route uses verbatim: <c>hc:&lt;id&gt;</c> or <c>ol:&lt;workKey&gt;</c>.</summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>Gets or sets the title.</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Gets or sets the first author's name, or null.</summary>
        public string? Author { get; set; }

        /// <summary>Gets or sets the cover URL, or null.</summary>
        public string? CoverUrl { get; set; }

        /// <summary>Gets or sets the (first) publication year, or null.</summary>
        public int? Year { get; set; }

        /// <summary>Gets or sets the release date as <c>yyyy-MM-dd</c> when the source gives a full date, or null.</summary>
        public string? ReleaseDate { get; set; }

        /// <summary>Gets or sets the description, or null.</summary>
        public string? Description { get; set; }

        /// <summary>Gets or sets how many readers have it on Hardcover (<c>users_count</c>), or null.</summary>
        public int? Readers { get; set; }

        /// <summary>Gets or sets the average rating 0–5, or null.</summary>
        public double? Rating { get; set; }

        /// <summary>Gets or sets how many ratings, or null.</summary>
        public int? RatingsCount { get; set; }

        /// <summary>Gets or sets whether an audiobook edition exists, or null when unknown.</summary>
        public bool? HasAudiobook { get; set; }

        /// <summary>Gets or sets the audiobook's running time in seconds (<c>audio_seconds</c>), or null when unknown.</summary>
        public int? AudioSeconds { get; set; }

        /// <summary>Gets or sets up to three genre names.</summary>
        public IReadOnlyList<string> Genres { get; set; } = Array.Empty<string>();

        /// <summary>Gets or sets the ISO 639-1 codes of the editions Hardcover lists (empty when it names none).</summary>
        public IReadOnlyList<string> Languages { get; set; } = Array.Empty<string>();

        /// <summary>Gets or sets the source's page for the book, or null.</summary>
        public string? Url { get; set; }
    }
}
