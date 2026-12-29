namespace Jellyfin.Plugin.CadenceConfig.Discover
{
    /// <summary>A MusicArtist Cadence has: its Jellyfin id and name.</summary>
    public sealed class CatalogArtist
    {
        /// <summary>Initializes a new instance of the <see cref="CatalogArtist"/> class.</summary>
        /// <param name="id">The Jellyfin item id (32 hex digits).</param>
        /// <param name="name">The artist name.</param>
        public CatalogArtist(string id, string? name)
        {
            Id = id;
            Name = name ?? string.Empty;
        }

        /// <summary>Gets the Jellyfin item id.</summary>
        public string Id { get; }

        /// <summary>Gets the name.</summary>
        public string Name { get; }
    }
}
