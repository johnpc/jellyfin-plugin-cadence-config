using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.CadenceConfig.Discover;
using MediaBrowser.Controller.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.CadenceConfig.Api
{
    /// <summary>
    /// <c>/Cadence/Discover</c>: what a signed-in user can add to Cadence from Deezer — playlists to
    /// follow, trending artists and albums, new releases from the artists they like — each marked with
    /// whether Cadence already has it. Caller-scoped from the verified token (no userId parameter).
    /// Thin plumbing over <see cref="DiscoverService"/>; a Deezer failure yields empty sections, never 5xx.
    /// </summary>
    [ApiController]
    [Authorize]
    [Route("Cadence/Discover")]
    [ExcludeFromCodeCoverage]
    public class DiscoverController : ControllerBase
    {
        private readonly DiscoverService _discover;
        private readonly IAuthorizationContext _authContext;

        /// <summary>Initializes a new instance of the <see cref="DiscoverController"/> class.</summary>
        /// <param name="discover">The Discover service.</param>
        /// <param name="authContext">Resolves the caller from the request's token.</param>
        public DiscoverController(DiscoverService discover, IAuthorizationContext authContext)
        {
            _discover = discover;
            _authContext = authContext;
        }

        /// <summary>Deezer playlists: the chart + editorial shelf, or search hits when <paramref name="q"/> is set.</summary>
        /// <param name="q">The search text, or blank for the shelf.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The playlists, each marked with whether the caller follows it.</returns>
        [HttpGet("Playlists")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<ActionResult<DiscoverPlaylistsResult>> Playlists([FromQuery] string? q, CancellationToken cancellationToken)
        {
            var caller = await CallerAsync().ConfigureAwait(false);
            if (caller == null)
            {
                return Forbid();
            }

            return await _discover.PlaylistsAsync(caller.Value, q, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>One Deezer playlist's card by id, for a cold deep link to its Discover page.</summary>
        /// <param name="deezerId">Deezer's playlist id.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The card, or 404 when Deezer has no such public playlist.</returns>
        [HttpGet("Playlists/{deezerId}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<DiscoverPlaylist>> Playlist([FromRoute] string deezerId, CancellationToken cancellationToken)
        {
            var caller = await CallerAsync().ConfigureAwait(false);
            if (caller == null)
            {
                return Forbid();
            }

            var playlist = await _discover.PlaylistAsync(caller.Value, deezerId, cancellationToken).ConfigureAwait(false);
            return playlist == null ? NotFound() : playlist;
        }

        /// <summary>How much of a Deezer playlist Cadence has, track by track.</summary>
        /// <param name="deezerId">Deezer's playlist id.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The coverage (empty when Deezer would not give the playlist).</returns>
        [HttpGet("Playlists/{deezerId}/Coverage")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<ActionResult<PlaylistCoverage>> Coverage([FromRoute] string deezerId, CancellationToken cancellationToken)
        {
            var caller = await CallerAsync().ConfigureAwait(false);
            if (caller == null)
            {
                return Forbid();
            }

            return await _discover.CoverageAsync(deezerId, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Deezer's charted artists and albums, each marked with where it stands on Cadence.</summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The trending artists and albums.</returns>
        [HttpGet("Trending")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<ActionResult<TrendingResult>> Trending(CancellationToken cancellationToken)
        {
            var caller = await CallerAsync().ConfigureAwait(false);
            if (caller == null)
            {
                return Forbid();
            }

            return await _discover.TrendingAsync(cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Releases of the last 90 days from the artists the caller likes.</summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The new releases and how many favorite artists were scanned.</returns>
        [HttpGet("NewReleases")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<ActionResult<NewReleasesResult>> NewReleases(CancellationToken cancellationToken)
        {
            var caller = await CallerAsync().ConfigureAwait(false);
            if (caller == null)
            {
                return Forbid();
            }

            return await _discover.NewReleasesAsync(caller.Value, cancellationToken).ConfigureAwait(false);
        }

        private async Task<Guid?> CallerAsync()
        {
            var info = await _authContext.GetAuthorizationInfo(Request).ConfigureAwait(false);
            return CallerScope.Resolve(info.UserId, Guid.Empty);
        }
    }
}
