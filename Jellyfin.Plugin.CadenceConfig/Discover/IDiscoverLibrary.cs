using System;
using System.Collections.Generic;
using Jellyfin.Plugin.CadenceConfig.Deezer;

namespace Jellyfin.Plugin.CadenceConfig.Discover
{
    /// <summary>
    /// What Discover reads from the Jellyfin side: what Cadence has, what the caller likes and what
    /// the caller follows. Plumbing implements it; the service decides with it.
    /// </summary>
    public interface IDiscoverLibrary
    {
        /// <summary>Every artist and album Cadence has (cached for a few minutes).</summary>
        /// <returns>The catalog snapshot.</returns>
        CatalogSnapshot Catalog();

        /// <summary>The library's TrackKey → item id index (cached for a few minutes).</summary>
        /// <returns>The index.</returns>
        IReadOnlyDictionary<TrackKey, string> TrackIndex();

        /// <summary>The names of the MusicArtists the caller marked as favorites.</summary>
        /// <param name="caller">The caller.</param>
        /// <returns>The names (unsorted, possibly duplicated).</returns>
        IReadOnlyList<string> FavoriteArtistNames(Guid caller);

        /// <summary>The mirrored Jellyfin playlist id when the caller follows a Deezer playlist, else null.</summary>
        /// <param name="caller">The caller.</param>
        /// <param name="deezerId">Deezer's playlist id.</param>
        /// <returns>The Jellyfin playlist id, or null when not following.</returns>
        string? FollowedPlaylistId(Guid caller, string deezerId);
    }
}
