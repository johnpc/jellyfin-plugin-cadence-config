using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.CadenceConfig.BooksDiscover;
using Jellyfin.Plugin.CadenceConfig.Community;
using Jellyfin.Plugin.CadenceConfig.Shelf;
using MediaBrowser.Controller.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.CadenceConfig.Api
{
    /// <summary>
    /// <c>/Cadence/Books/Discover</c>: what a signed-in user can add to Cadence from the book catalog
    /// (Hardcover, else Open Library) — trending and popular new audiobooks, new books from the authors
    /// already on Cadence, anything they search for — each marked with whether Cadence already has it; and,
    /// with BookGrab configured, its status, the editions to pick from and the grab itself — a queued grab is
    /// also remembered as the caller's shelf request (<see cref="ShelfRequestService"/>), so the book lands on
    /// their bookshelf when it arrives; and what this server's other readers are up to (<see cref="CommunityService"/>).
    /// Caller-scoped from the verified token (no userId parameter). Thin plumbing over
    /// <see cref="BooksDiscoverService"/>; a catalog failure yields empty sections, never 5xx.
    /// </summary>
    [ApiController]
    [Authorize]
    [Route("Cadence/Books/Discover")]
    [ExcludeFromCodeCoverage]
    public class BooksDiscoverController : ControllerBase
    {
        private readonly BooksDiscoverService _books;
        private readonly ShelfRequestService _requests;
        private readonly CommunityService _community;
        private readonly IAuthorizationContext _authContext;

        /// <summary>Initializes a new instance of the <see cref="BooksDiscoverController"/> class.</summary>
        /// <param name="books">The Discover books service.</param>
        /// <param name="requests">Remembers who asked for what, so the book reaches their shelf.</param>
        /// <param name="community">What this server's readers finished, are reading, rated and shelved.</param>
        /// <param name="authContext">Resolves the caller from the request's token.</param>
        public BooksDiscoverController(BooksDiscoverService books, ShelfRequestService requests, CommunityService community, IAuthorizationContext authContext)
        {
            _books = books;
            _requests = requests;
            _community = community;
            _authContext = authContext;
        }

        /// <summary>
        /// What readers on this server are up to: books finished, being read, rated and shelved — newest
        /// first, at most 20, each marked <c>Mine</c> when the caller is behind it. Usernames are those of this
        /// server's own users and go only to its signed-in users.
        /// </summary>
        /// <returns>The items.</returns>
        [HttpGet("Community")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<ActionResult<CommunityResult>> Community()
        {
            var caller = await CallerAsync().ConfigureAwait(false);
            if (caller == null)
            {
                return Forbid();
            }

            return _community.ForCaller(caller.Value);
        }

        /// <summary>The books trending now, each marked with where it stands on Cadence.</summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The books.</returns>
        [HttpGet("Trending")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<ActionResult<DiscoverBooksResult>> Trending(CancellationToken cancellationToken)
        {
            if (await CallerAsync().ConfigureAwait(false) == null)
            {
                return Forbid();
            }

            return await _books.TrendingAsync(cancellationToken).ConfigureAwait(false);
        }

        /// <summary>The most-read books released in the last 60 days (Hardcover; empty without a token).</summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The books.</returns>
        [HttpGet("PopularNew")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<ActionResult<DiscoverBooksResult>> PopularNew(CancellationToken cancellationToken)
        {
            if (await CallerAsync().ConfigureAwait(false) == null)
            {
                return Forbid();
            }

            return await _books.PopularNewAsync(cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Catalog search hits for <paramref name="q"/>, decorated; empty for a blank query.</summary>
        /// <param name="q">The search text.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The books.</returns>
        [HttpGet("Search")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<ActionResult<DiscoverBooksResult>> Search([FromQuery] string? q, CancellationToken cancellationToken)
        {
            if (await CallerAsync().ConfigureAwait(false) == null)
            {
                return Forbid();
            }

            return await _books.SearchAsync(q, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>Books of this year and last from the authors already on Cadence.</summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The books and how many authors were scanned.</returns>
        [HttpGet("NewReleases")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<ActionResult<BookNewReleasesResult>> NewReleases(CancellationToken cancellationToken)
        {
            if (await CallerAsync().ConfigureAwait(false) == null)
            {
                return Forbid();
            }

            return await _books.NewReleasesAsync(cancellationToken).ConfigureAwait(false);
        }

        /// <summary>One book with its description, for the detail page.</summary>
        /// <param name="key">The key as a card carried it (<c>hc:&lt;id&gt;</c> or <c>ol:&lt;workKey&gt;</c>).</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The book; 404 when the catalog has no such book.</returns>
        [HttpGet("Book/{key}")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<DiscoverBookDetail>> Book([FromRoute] string key, CancellationToken cancellationToken)
        {
            if (await CallerAsync().ConfigureAwait(false) == null)
            {
                return Forbid();
            }

            var book = await _books.BookAsync(key, cancellationToken).ConfigureAwait(false);
            return book == null ? NotFound() : book;
        }

        /// <summary>Whether a book can be added right now (BookGrab's status in words). Never 5xx.</summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The status.</returns>
        [HttpGet("Status")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<ActionResult<BookGrabStatusResult>> Status(CancellationToken cancellationToken)
        {
            if (await CallerAsync().ConfigureAwait(false) == null)
            {
                return Forbid();
            }

            return await _books.StatusAsync(cancellationToken).ConfigureAwait(false);
        }

        /// <summary>The audiobook editions BookGrab finds for a title, m4b first then most seeded.</summary>
        /// <param name="title">The book title.</param>
        /// <param name="author">The author, or blank.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The editions, or BookGrab's error sentence; 400 for a blank title; 404 when no BookGrab URL is configured.</returns>
        [HttpGet("Editions")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<BookEditionsResult>> Editions([FromQuery] string? title, [FromQuery] string? author, CancellationToken cancellationToken)
        {
            if (await CallerAsync().ConfigureAwait(false) == null)
            {
                return Forbid();
            }

            if (string.IsNullOrWhiteSpace(title))
            {
                return BadRequest("title is required.");
            }

            var editions = await _books.EditionsAsync(title, author, cancellationToken).ConfigureAwait(false);
            return editions == null ? NotFound() : editions;
        }

        /// <summary>
        /// Asks BookGrab to fetch an edition; only when it accepts does the book read as being added (24 h) and
        /// get remembered as the caller's request, to land on their shelf when it arrives.
        /// </summary>
        /// <param name="body">The edition's torrent link and the book it is for.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>200 BookGrab's acknowledgement; 400 a blank link or title; 404 no BookGrab configured; 502 <c>{ Error, Code, Hint }</c>.</returns>
        [HttpPost("Grab")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status502BadGateway)]
        public async Task<ActionResult<BookGrabResult>> Grab([FromBody] BookGrabRequest body, CancellationToken cancellationToken)
        {
            var caller = await CallerAsync().ConfigureAwait(false);
            if (caller == null)
            {
                return Forbid();
            }

            if (string.IsNullOrWhiteSpace(body.TorrentLink) || string.IsNullOrWhiteSpace(body.Title))
            {
                return BadRequest("TorrentLink and Title are required.");
            }

            var outcome = await _books.GrabAsync(body, cancellationToken).ConfigureAwait(false);
            if (outcome.Status == GrabStatus.Queued)
            {
                _requests.Record(caller.Value, body.Title, body.Author);
            }

            return outcome.Status switch
            {
                GrabStatus.Queued => outcome.Result!,
                GrabStatus.NotConfigured => NotFound(),
                _ => StatusCode(StatusCodes.Status502BadGateway, outcome.Failure),
            };
        }

        private async Task<Guid?> CallerAsync()
        {
            var info = await _authContext.GetAuthorizationInfo(Request).ConfigureAwait(false);
            return CallerScope.Resolve(info.UserId, Guid.Empty);
        }
    }
}
