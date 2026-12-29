using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Data.Enums;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Playlists;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.Playlists;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.CadenceConfig.Sync
{
    /// <summary>
    /// The Jellyfin-playlist side of an import or sync: find-or-create the mirrored playlist, add only the
    /// tracks it lacks (<see cref="PlaylistSync.ComputeAdditions"/> decides which), mark it public. Live
    /// Jellyfin plumbing with no decisions of its own, so excluded from coverage.
    /// </summary>
    [ExcludeFromCodeCoverage]
    public sealed class PlaylistWriter
    {
        private readonly ILibraryManager _libraryManager;
        private readonly IPlaylistManager _playlistManager;
        private readonly ILogger<PlaylistWriter> _logger;

        /// <summary>Initializes a new instance of the <see cref="PlaylistWriter"/> class.</summary>
        /// <param name="libraryManager">Jellyfin library manager (resolve playlist entities).</param>
        /// <param name="playlistManager">Jellyfin playlist manager (create/read/fill playlists).</param>
        /// <param name="logger">The logger.</param>
        public PlaylistWriter(ILibraryManager libraryManager, IPlaylistManager playlistManager, ILogger<PlaylistWriter> logger)
        {
            _libraryManager = libraryManager;
            _playlistManager = playlistManager;
            _logger = logger;
        }

        /// <summary>The subscription's existing Jellyfin playlist when it still exists for the user, else a new one.</summary>
        /// <param name="existing">The saved subscription, or null.</param>
        /// <param name="title">The name for a new playlist.</param>
        /// <param name="userId">The owner.</param>
        /// <returns>The Jellyfin playlist id.</returns>
        public async Task<string> ResolveAsync(DeezerSubscription? existing, string title, Guid userId)
        {
            if (existing != null
                && Guid.TryParse(existing.JellyfinPlaylistId, out var id)
                && _playlistManager.GetPlaylistForUser(id, userId) != null)
            {
                return existing.JellyfinPlaylistId;
            }

            var created = await _playlistManager.CreatePlaylist(new PlaylistCreationRequest
            {
                Name = title,
                UserId = userId,
                MediaType = MediaType.Audio,
            }).ConfigureAwait(false);
            return created.Id;
        }

        /// <summary>Adds the candidates the playlist does not already hold. Additive only.</summary>
        /// <param name="playlistId">The Jellyfin playlist id.</param>
        /// <param name="userId">The owner.</param>
        /// <param name="candidateIds">Owned item ids, in playlist order.</param>
        /// <returns>How many were added.</returns>
        public async Task<int> AddNewTracksAsync(string playlistId, Guid userId, IReadOnlyList<string> candidateIds)
        {
            if (!Guid.TryParse(playlistId, out var playlistGuid))
            {
                return 0;
            }

            var playlist = _playlistManager.GetPlaylistForUser(playlistGuid, userId);
            var existingIds = playlist == null
                ? Enumerable.Empty<string>()
                : playlist.GetManageableItems().Select(entry => entry.Item2.Id.ToString("N"));

            var additions = PlaylistSync.ComputeAdditions(existingIds, candidateIds);
            if (additions.Count == 0)
            {
                return 0;
            }

            var itemGuids = additions.Select(id => Guid.ParseExact(id, "N")).ToArray();
            await _playlistManager.AddItemToPlaylistAsync(playlistGuid, itemGuids, position: null, userId).ConfigureAwait(false);
            return additions.Count;
        }

        /// <summary>Marks the playlist public (OpenAccess) on the entity; UpdatePlaylist needs a request user.</summary>
        /// <param name="playlistId">The Jellyfin playlist id.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>A task.</returns>
        public async Task MakePublicAsync(string playlistId, CancellationToken cancellationToken)
        {
            if (Guid.TryParse(playlistId, out var pid)
                && _libraryManager.GetItemById(pid) is Playlist playlist
                && !playlist.OpenAccess)
            {
                playlist.OpenAccess = true;
                await playlist.UpdateToRepositoryAsync(ItemUpdateType.MetadataEdit, cancellationToken).ConfigureAwait(false);
                _logger.LogInformation("Deezer import: marked '{Name}' public.", playlist.Name);
            }
        }
    }
}
