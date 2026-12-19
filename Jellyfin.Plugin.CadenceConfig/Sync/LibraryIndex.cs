using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Jellyfin.Data.Enums;
using Jellyfin.Plugin.CadenceConfig.Deezer;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Audio;
using MediaBrowser.Controller.Library;

namespace Jellyfin.Plugin.CadenceConfig.Sync
{
    /// <summary>
    /// Builds the normalized (artist, title) → item id index of a user's audio library that the
    /// <see cref="DeezerMatcher"/> resolves Deezer tracks against. Every item is indexed under its
    /// <see cref="TrackKeyCandidates"/>: exact key first (pass 1), looser variants second (pass 2). Extracted from the import service so
    /// each file stays within the line limit; the mapping itself is straight library plumbing.
    /// </summary>
    // Excluded from coverage: thin ILibraryManager query plumbing (enumerate audio → key map),
    // like the other library-query helpers. The matching LOGIC (TrackKey) is separately tested.
    [ExcludeFromCodeCoverage]
    public static class LibraryIndex
    {
        /// <summary>
        /// Builds the TrackKey → item id map for the user's audio items. Exact keys win over derived
        /// ones; within a pass the first item wins on collisions.
        /// </summary>
        /// <param name="libraryManager">The Jellyfin library manager to enumerate audio items.</param>
        /// <param name="userId">The user whose library to index (reserved for future per-user scoping).</param>
        /// <returns>The TrackKey → item id map.</returns>
        public static Dictionary<TrackKey, string> Build(ILibraryManager libraryManager, Guid userId)
        {
            _ = userId;
            var items = libraryManager.GetItemList(new InternalItemsQuery
            {
                IncludeItemTypes = new[] { BaseItemKind.Audio },
                Recursive = true,
            });

            var audio = items.OfType<Audio>().ToList();
            var index = new Dictionary<TrackKey, string>();

            // Pass 1: exact (first artist, title) keys, so an exact-titled item always owns its key.
            foreach (var item in audio)
            {
                var keys = TrackKeyCandidates.ForLibraryItem(item.Artists, item.AlbumArtists, item.Name);
                if (keys.Count > 0)
                {
                    index.TryAdd(keys[0], item.Id.ToString("N"));
                }
            }

            // Pass 2: looser variants (primary artist, album artist, title minus parentheticals) only
            // where no exact key already claimed the slot.
            foreach (var item in audio)
            {
                var keys = TrackKeyCandidates.ForLibraryItem(item.Artists, item.AlbumArtists, item.Name);
                for (var i = 1; i < keys.Count; i++)
                {
                    index.TryAdd(keys[i], item.Id.ToString("N"));
                }
            }

            return index;
        }
    }
}
