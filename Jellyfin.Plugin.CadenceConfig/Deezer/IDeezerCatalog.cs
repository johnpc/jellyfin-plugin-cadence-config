using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Jellyfin.Plugin.CadenceConfig.Deezer
{
    /// <summary>
    /// What Discover reads from Deezer's public catalog. Every method answers with an empty list (or
    /// null for a single lookup) when Deezer fails — a failing section is empty, never an error.
    /// </summary>
    public interface IDeezerCatalog
    {
        /// <summary>Playlists matching a search (<c>search/playlist</c>, 25 at most).</summary>
        /// <param name="query">The search text.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The matching playlists.</returns>
        Task<IReadOnlyList<DeezerCatalogPlaylist>> SearchPlaylistsAsync(string query, CancellationToken cancellationToken);

        /// <summary>The top charted playlists (<c>chart/0/playlists</c>).</summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The playlists.</returns>
        Task<IReadOnlyList<DeezerCatalogPlaylist>> ChartPlaylistsAsync(CancellationToken cancellationToken);

        /// <summary>The editorial playlist shelf (<c>editorial/0/charts</c>).</summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The playlists.</returns>
        Task<IReadOnlyList<DeezerCatalogPlaylist>> EditorialPlaylistsAsync(CancellationToken cancellationToken);

        /// <summary>The top charted artists (<c>chart/0/artists</c>).</summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The artists.</returns>
        Task<IReadOnlyList<DeezerCatalogArtist>> ChartArtistsAsync(CancellationToken cancellationToken);

        /// <summary>The top charted albums (<c>chart/0/albums</c>).</summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The albums.</returns>
        Task<IReadOnlyList<DeezerCatalogAlbum>> ChartAlbumsAsync(CancellationToken cancellationToken);

        /// <summary>The best artist match for a name (<c>search/artist</c>, first hit).</summary>
        /// <param name="name">The artist name.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The artist, or null when nothing matched or Deezer failed.</returns>
        Task<DeezerCatalogArtist?> SearchArtistAsync(string name, CancellationToken cancellationToken);

        /// <summary>An artist's most recent releases (<c>artist/{id}/albums</c>, 10 at most).</summary>
        /// <param name="artistId">Deezer's artist id.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The albums, newest first as Deezer orders them.</returns>
        Task<IReadOnlyList<DeezerCatalogAlbum>> ArtistAlbumsAsync(long artistId, CancellationToken cancellationToken);

        /// <summary>One public playlist's shelf fields by id; null when Deezer has no such public playlist.</summary>
        /// <param name="id">Deezer's playlist id.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The playlist, or null.</returns>
        Task<DeezerCatalogPlaylist?> PlaylistAsync(long id, CancellationToken cancellationToken);

        /// <summary>Every track of a public playlist.</summary>
        /// <param name="deezerId">The playlist id.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The tracks, or null when the playlist is private, missing or unreadable.</returns>
        Task<IReadOnlyList<DeezerTrack>?> PlaylistTracksAsync(string deezerId, CancellationToken cancellationToken);
    }
}
