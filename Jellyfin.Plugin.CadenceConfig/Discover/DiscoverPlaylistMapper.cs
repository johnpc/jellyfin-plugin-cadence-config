using System;
using System.Collections.Generic;
using System.Globalization;
using Jellyfin.Plugin.CadenceConfig.Deezer;

namespace Jellyfin.Plugin.CadenceConfig.Discover
{
    /// <summary>
    /// Shapes Deezer playlists for the Discover shelf: merges the chart and editorial lists without
    /// duplicates (chart first) and marks the ones the caller already follows. Pure.
    /// </summary>
    public static class DiscoverPlaylistMapper
    {
        /// <summary>The shelf: chart playlists, then editorial ones not already listed.</summary>
        /// <param name="chart">Deezer's chart playlists.</param>
        /// <param name="editorial">Deezer's editorial playlists.</param>
        /// <returns>The merged list, distinct by id.</returns>
        public static IReadOnlyList<DeezerCatalogPlaylist> Shelf(IEnumerable<DeezerCatalogPlaylist> chart, IEnumerable<DeezerCatalogPlaylist> editorial)
        {
            var seen = new HashSet<long>();
            var result = new List<DeezerCatalogPlaylist>();
            foreach (var p in chart)
            {
                if (seen.Add(p.Id))
                {
                    result.Add(p);
                }
            }

            foreach (var p in editorial)
            {
                if (seen.Add(p.Id))
                {
                    result.Add(p);
                }
            }

            return result;
        }

        /// <summary>Maps a Deezer playlist to its card.</summary>
        /// <param name="playlist">The Deezer playlist.</param>
        /// <param name="followedPlaylistId">The mirrored Jellyfin playlist id when the caller follows it (null = not following).</param>
        /// <returns>The card.</returns>
        public static DiscoverPlaylist Map(DeezerCatalogPlaylist playlist, string? followedPlaylistId)
        {
            return new DiscoverPlaylist
            {
                DeezerId = playlist.Id.ToString(CultureInfo.InvariantCulture),
                Title = playlist.Title ?? string.Empty,
                Picture = playlist.PictureMedium,
                TrackCount = playlist.NbTracks,
                Creator = playlist.User?.Name,
                Following = followedPlaylistId != null,
                JellyfinPlaylistId = CompactId(followedPlaylistId),
            };
        }

        /// <summary>A Jellyfin id as the client expects it (32 hex digits); null for none.</summary>
        /// <param name="raw">The stored id (dashed or compact).</param>
        /// <returns>The compact id, or null.</returns>
        public static string? CompactId(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return null;
            }

            return Guid.TryParse(raw, out var id) ? id.ToString("N") : raw;
        }
    }
}
