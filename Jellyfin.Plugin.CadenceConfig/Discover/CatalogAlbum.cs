using System.Collections.Generic;

namespace Jellyfin.Plugin.CadenceConfig.Discover
{
    /// <summary>A MusicAlbum Cadence has: its Jellyfin id, title and every credited artist.</summary>
    public sealed class CatalogAlbum
    {
        /// <summary>Initializes a new instance of the <see cref="CatalogAlbum"/> class.</summary>
        /// <param name="id">The Jellyfin item id (32 hex digits).</param>
        /// <param name="title">The album title.</param>
        /// <param name="artists">The album artists and track artists credited on it.</param>
        public CatalogAlbum(string id, string? title, IReadOnlyList<string> artists)
        {
            Id = id;
            Title = title ?? string.Empty;
            Artists = artists;
        }

        /// <summary>Gets the Jellyfin item id.</summary>
        public string Id { get; }

        /// <summary>Gets the title.</summary>
        public string Title { get; }

        /// <summary>Gets the credited artists.</summary>
        public IReadOnlyList<string> Artists { get; }
    }
}
