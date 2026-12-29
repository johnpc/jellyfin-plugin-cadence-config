using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Jellyfin.Data.Enums;
using Jellyfin.Plugin.CadenceConfig.Discover;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Audio;
using MediaBrowser.Controller.Library;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>
    /// Thin Jellyfin plumbing behind <see cref="IAudiobookLibrary"/>: enumerates AudioBook items (the same
    /// query the Storyteller bridge uses) into an <see cref="AudiobookSnapshot"/>, kept for <see cref="Ttl"/>.
    /// The author is the first album artist, else the first artist. No decisions here.
    /// </summary>
    [ExcludeFromCodeCoverage]
    public sealed class JellyfinAudiobookLibrary : IAudiobookLibrary
    {
        /// <summary>How long the library-wide snapshot is reused.</summary>
        public static readonly TimeSpan Ttl = TimeSpan.FromMinutes(5);

        private readonly ILibraryManager _libraryManager;
        private readonly SnapshotCache<AudiobookSnapshot> _snapshot;

        /// <summary>Initializes a new instance of the <see cref="JellyfinAudiobookLibrary"/> class.</summary>
        /// <param name="libraryManager">The library manager.</param>
        public JellyfinAudiobookLibrary(ILibraryManager libraryManager)
        {
            _libraryManager = libraryManager;
            _snapshot = new SnapshotCache<AudiobookSnapshot>(Build, Ttl, () => DateTimeOffset.UtcNow);
        }

        /// <inheritdoc />
        public AudiobookSnapshot Snapshot() => _snapshot.Get();

        private AudiobookSnapshot Build()
        {
            var items = _libraryManager.GetItemList(new InternalItemsQuery
            {
                IncludeItemTypes = new[] { BaseItemKind.AudioBook },
                Recursive = true,
            });
            return new AudiobookSnapshot(items.OfType<Audio>().Select(a => new AudiobookEntry(
                a.Id.ToString("N"),
                a.Name,
                a.Album,
                a.AlbumArtists.Count > 0 ? a.AlbumArtists[0] : a.Artists.Count > 0 ? a.Artists[0] : null,
                a.IndexNumber)));
        }
    }
}
