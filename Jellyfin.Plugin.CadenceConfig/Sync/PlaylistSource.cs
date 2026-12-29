using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.CadenceConfig.AppleMusic;
using Jellyfin.Plugin.CadenceConfig.Deezer;

namespace Jellyfin.Plugin.CadenceConfig.Sync
{
    /// <summary>
    /// Reads a playlist from whichever service its reference belongs to. Apple Music ids start with
    /// <c>pl.</c> and Deezer ids are numeric, so one id field identifies both the service and the playlist
    /// (subscriptions saved before Apple Music support keep working unchanged).
    /// </summary>
    public sealed class PlaylistSource
    {
        private readonly DeezerClient _deezer;
        private readonly AppleMusicPlaylistClient _appleMusic;

        /// <summary>Initializes a new instance of the <see cref="PlaylistSource"/> class.</summary>
        /// <param name="deezer">The Deezer client.</param>
        /// <param name="appleMusic">The Apple Music client.</param>
        public PlaylistSource(DeezerClient deezer, AppleMusicPlaylistClient appleMusic)
        {
            _deezer = deezer;
            _appleMusic = appleMusic;
        }

        /// <summary>Extracts the playlist id from a link or bare id of either service.</summary>
        /// <param name="playlistRef">The reference a user pasted.</param>
        /// <returns>The id, or null when neither service recognizes it.</returns>
        public static string? ParseId(string? playlistRef) =>
            AppleMusicPlaylistId.Parse(playlistRef) ?? DeezerPlaylistUrl.ParseId(playlistRef);

        /// <summary>Which service a reference belongs to (Apple Music ids start with <c>pl.</c>; everything else is Deezer).</summary>
        /// <param name="playlistRef">The reference a user pasted.</param>
        /// <returns>The service.</returns>
        public static PlaylistService ServiceOf(string? playlistRef) =>
            AppleMusicPlaylistId.Parse(playlistRef) is null ? PlaylistService.Deezer : PlaylistService.AppleMusic;

        /// <summary>Fetches a playlist's title and tracks.</summary>
        /// <param name="playlistRef">A playlist link or bare id.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The playlist, or null when it could not be read.</returns>
        public Task<DeezerImport?> FetchPlaylistAsync(string? playlistRef, CancellationToken cancellationToken) =>
            AppleMusicPlaylistId.Parse(playlistRef) is { } appleMusicId
                ? _appleMusic.FetchPlaylistAsync(appleMusicId, cancellationToken)
                : _deezer.FetchPlaylistAsync(playlistRef, cancellationToken);
    }
}
