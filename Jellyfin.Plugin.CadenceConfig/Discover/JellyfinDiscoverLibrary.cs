using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Jellyfin.Data.Enums;
using Jellyfin.Plugin.CadenceConfig.Deezer;
using Jellyfin.Plugin.CadenceConfig.Sync;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Audio;
using MediaBrowser.Controller.Library;

namespace Jellyfin.Plugin.CadenceConfig.Discover
{
    /// <summary>
    /// Thin Jellyfin plumbing behind <see cref="IDiscoverLibrary"/>: enumerates MusicArtist/MusicAlbum
    /// items into a <see cref="CatalogSnapshot"/>, builds the track index with <see cref="LibraryIndex"/>,
    /// reads the caller's favorite artists and their Deezer subscriptions. The two library-wide
    /// enumerations are each kept for <see cref="Ttl"/>. No decisions here.
    /// </summary>
    [ExcludeFromCodeCoverage]
    public sealed class JellyfinDiscoverLibrary : IDiscoverLibrary
    {
        /// <summary>How long the library-wide snapshots are reused.</summary>
        public static readonly TimeSpan Ttl = TimeSpan.FromMinutes(5);

        private readonly ILibraryManager _libraryManager;
        private readonly IUserManager _userManager;
        private readonly SnapshotCache<CatalogSnapshot> _catalog;
        private readonly SnapshotCache<Dictionary<TrackKey, string>> _index;

        /// <summary>Initializes a new instance of the <see cref="JellyfinDiscoverLibrary"/> class.</summary>
        /// <param name="libraryManager">The library manager.</param>
        /// <param name="userManager">The user manager.</param>
        public JellyfinDiscoverLibrary(ILibraryManager libraryManager, IUserManager userManager)
        {
            _libraryManager = libraryManager;
            _userManager = userManager;
            _catalog = new SnapshotCache<CatalogSnapshot>(BuildCatalog, Ttl, () => DateTimeOffset.UtcNow);
            _index = new SnapshotCache<Dictionary<TrackKey, string>>(() => LibraryIndex.Build(_libraryManager, Guid.Empty), Ttl, () => DateTimeOffset.UtcNow);
        }

        /// <inheritdoc />
        public CatalogSnapshot Catalog() => _catalog.Get();

        /// <inheritdoc />
        public IReadOnlyDictionary<TrackKey, string> TrackIndex() => _index.Get();

        /// <inheritdoc />
        public IReadOnlyList<string> FavoriteArtistNames(Guid caller)
        {
            var user = _userManager.GetUserById(caller);
            if (user == null)
            {
                return Array.Empty<string>();
            }

            return _libraryManager.GetItemList(new InternalItemsQuery(user)
            {
                IncludeItemTypes = new[] { BaseItemKind.MusicArtist },
                IsFavorite = true,
                Recursive = true,
            }).Select(i => i.Name).ToList();
        }

        /// <inheritdoc />
        public string? FollowedPlaylistId(Guid caller, string deezerId) =>
            DeezerSubscriptionStore.Find(caller, deezerId)?.JellyfinPlaylistId;

        private CatalogSnapshot BuildCatalog()
        {
            var artists = _libraryManager.GetItemList(new InternalItemsQuery
            {
                IncludeItemTypes = new[] { BaseItemKind.MusicArtist },
                Recursive = true,
            }).Select(i => new CatalogArtist(i.Id.ToString("N"), i.Name));

            var albums = _libraryManager.GetItemList(new InternalItemsQuery
            {
                IncludeItemTypes = new[] { BaseItemKind.MusicAlbum },
                Recursive = true,
            }).OfType<MusicAlbum>().Select(a => new CatalogAlbum(
                a.Id.ToString("N"),
                a.Name,
                a.AlbumArtists.Concat(a.Artists).ToList()));

            return new CatalogSnapshot(artists, albums);
        }
    }
}
