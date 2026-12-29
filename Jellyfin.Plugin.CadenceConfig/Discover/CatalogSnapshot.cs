using System;
using System.Collections.Generic;
using System.Linq;

namespace Jellyfin.Plugin.CadenceConfig.Discover
{
    /// <summary>
    /// What Cadence has, indexed for the on-Cadence checks: artists by <see cref="NameKey"/>, albums by
    /// title key. Built from one library enumeration and reused for a few minutes (see
    /// <see cref="SnapshotCache{T}"/>), so decorating twenty chart entries costs no library queries.
    /// </summary>
    public sealed class CatalogSnapshot
    {
        /// <summary>An empty catalog (nothing is on Cadence).</summary>
        public static readonly CatalogSnapshot Empty = new(Array.Empty<CatalogArtist>(), Array.Empty<CatalogAlbum>());

        private readonly Dictionary<string, string> _artistIdByKey = new(StringComparer.Ordinal);
        private readonly Dictionary<string, List<CatalogAlbum>> _albumsByTitleKey = new(StringComparer.Ordinal);

        /// <summary>Initializes a new instance of the <see cref="CatalogSnapshot"/> class.</summary>
        /// <param name="artists">Every MusicArtist. On a duplicate name the first wins.</param>
        /// <param name="albums">Every MusicAlbum.</param>
        public CatalogSnapshot(IEnumerable<CatalogArtist> artists, IEnumerable<CatalogAlbum> albums)
        {
            foreach (var artist in artists)
            {
                var key = NameKey.Of(artist.Name);
                if (key.Length > 0)
                {
                    _artistIdByKey.TryAdd(key, artist.Id);
                }
            }

            foreach (var album in albums)
            {
                var key = NameKey.Of(album.Title);
                if (key.Length == 0)
                {
                    continue;
                }

                if (!_albumsByTitleKey.TryGetValue(key, out var list))
                {
                    list = new List<CatalogAlbum>();
                    _albumsByTitleKey[key] = list;
                }

                list.Add(album);
            }
        }

        /// <summary>Gets how many distinct artist names are indexed.</summary>
        public int ArtistCount => _artistIdByKey.Count;

        /// <summary>The Jellyfin id of the artist with that name, or null when Cadence lacks it.</summary>
        /// <param name="name">The artist name.</param>
        /// <returns>The MusicArtist id, or null.</returns>
        public string? FindArtist(string? name)
        {
            var key = NameKey.Of(name);
            return key.Length > 0 && _artistIdByKey.TryGetValue(key, out var id) ? id : null;
        }

        /// <summary>
        /// The Jellyfin id of the album with that title credited to that artist, or null. The artist
        /// must match — "Greatest Hits" by someone else is not this album.
        /// </summary>
        /// <param name="title">The album title.</param>
        /// <param name="artist">The album's artist.</param>
        /// <returns>The MusicAlbum id, or null.</returns>
        public string? FindAlbum(string? title, string? artist)
        {
            var titleKey = NameKey.Of(title);
            var artistKey = NameKey.Of(artist);
            if (titleKey.Length == 0 || artistKey.Length == 0 || !_albumsByTitleKey.TryGetValue(titleKey, out var candidates))
            {
                return null;
            }

            return candidates.FirstOrDefault(a => a.Artists.Any(n => NameKey.Of(n) == artistKey))?.Id;
        }
    }
}
