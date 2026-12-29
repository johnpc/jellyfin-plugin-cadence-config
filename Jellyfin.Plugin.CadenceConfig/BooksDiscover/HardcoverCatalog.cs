using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>
    /// Hardcover (api.hardcover.app GraphQL) as a <see cref="IBookCatalog"/>, asked first whenever the admin's
    /// token is set. The token is read per call (a dashboard change applies at once) and only ever travels
    /// from this server to Hardcover. Every failure — no token, network, non-2xx, a GraphQL error body — is
    /// logged at Warning and answered as null so Open Library can be asked instead.
    /// </summary>
    public sealed class HardcoverCatalog : IBookCatalog
    {
        private const string Endpoint = "https://api.hardcover.app/v1/graphql";

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly Func<string?> _token;
        private readonly Func<DateTimeOffset> _now;
        private readonly ILogger<HardcoverCatalog> _logger;
        private readonly RateLimitPause _pause = new();
        private readonly AuthorIdCache _authors = new();

        /// <summary>Initializes a new instance of the <see cref="HardcoverCatalog"/> class.</summary>
        /// <param name="httpClientFactory">The HTTP client factory (named client "CadenceConfig").</param>
        /// <param name="token">Supplies the currently configured API token (blank = not configured).</param>
        /// <param name="now">The clock (date ranges end today).</param>
        /// <param name="logger">The logger.</param>
        public HardcoverCatalog(IHttpClientFactory httpClientFactory, Func<string?> token, Func<DateTimeOffset> now, ILogger<HardcoverCatalog> logger)
        {
            _httpClientFactory = httpClientFactory;
            _token = token;
            _now = now;
            _logger = logger;
        }

        /// <summary>Gets a value indicating whether a Hardcover token is set.</summary>
        public bool IsConfigured => !string.IsNullOrWhiteSpace(_token());

        /// <inheritdoc />
        public async Task<IReadOnlyList<CatalogBook>?> TrendingAsync(CancellationToken cancellationToken)
        {
            var idsBody = await PostAsync(HardcoverQueries.Trending(Today()), null, cancellationToken).ConfigureAwait(false);
            var ids = idsBody == null ? null : Parse(HardcoverBookParser.TrendingIds, idsBody);
            if (ids == null)
            {
                return null;
            }

            if (ids.Count == 0)
            {
                return Array.Empty<CatalogBook>();
            }

            var books = await BooksAsync(HardcoverQueries.BooksByIds(ids), cancellationToken).ConfigureAwait(false);
            return books == null ? null : HardcoverBookParser.InOrder(ids, books);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<CatalogBook>?> PopularNewAsync(CancellationToken cancellationToken) =>
            EnglishShelf.Filter(await BooksAsync(HardcoverQueries.PopularNew(Today()), cancellationToken).ConfigureAwait(false));

        /// <inheritdoc />
        public async Task<IReadOnlyList<CatalogBook>?> SearchAsync(string query, CancellationToken cancellationToken)
        {
            var body = await PostAsync(HardcoverQueries.Search, query, cancellationToken).ConfigureAwait(false);
            var hits = body == null ? null : Parse(HardcoverBookParser.SearchHits, body);
            if (hits == null || hits.Count == 0)
            {
                return hits;
            }

            // Search documents carry no running time; one books-by-id call fills audio_seconds (and
            // anything else the document lacked). A failed fill keeps the plain hits.
            var ids = hits.Select(h => CatalogKey.HardcoverId(h.Key)).OfType<long>().ToList();
            var full = ids.Count == 0 ? null : await BooksAsync(HardcoverQueries.BooksByIds(ids), cancellationToken).ConfigureAwait(false);
            return full == null ? hits : SearchEnrichment.Apply(hits, full);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<CatalogBook>?> ByAuthorAsync(string author, CancellationToken cancellationToken)
        {
            if (!_authors.TryGet(author, _now(), out var authorId))
            {
                var body = await PostAsync(HardcoverQueries.AuthorSearch, author, cancellationToken).ConfigureAwait(false);
                var authorIds = body == null ? null : Parse(HardcoverBookParser.AuthorIds, body);
                if (authorIds == null)
                {
                    return null;
                }

                authorId = authorIds.Count == 0 ? null : authorIds[0];
                _authors.Put(author, authorId, _now());
            }

            if (authorId is not { } id)
            {
                // Hardcover answered and knows no such author: nothing new from them, which is an answer.
                return Array.Empty<CatalogBook>();
            }

            var books = await BooksAsync(HardcoverQueries.BooksByAuthor(id, Today()), cancellationToken).ConfigureAwait(false);
            return EnglishShelf.Filter(books);
        }

        /// <inheritdoc />
        public async Task<CatalogBook?> GetAsync(string id, CancellationToken cancellationToken)
        {
            if (!long.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out var bookId))
            {
                return null;
            }

            var body = await PostAsync(HardcoverQueries.Book(bookId), null, cancellationToken).ConfigureAwait(false);
            return body == null ? null : Parse(HardcoverBookParser.BookByPk, body);
        }

        private DateOnly Today() => DateOnly.FromDateTime(_now().UtcDateTime);

        private async Task<IReadOnlyList<CatalogBook>?> BooksAsync(string query, CancellationToken cancellationToken)
        {
            var body = await PostAsync(query, null, cancellationToken).ConfigureAwait(false);
            return body == null ? null : Parse(HardcoverBookParser.Books, body);
        }

        private async Task<string?> PostAsync(string query, string? q, CancellationToken cancellationToken)
        {
            var token = _token();
            if (string.IsNullOrWhiteSpace(token))
            {
                return null;
            }

            using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(Endpoint))
            {
                Content = q == null ? JsonContent.Create(new { query }) : JsonContent.Create(new { query, variables = new { q } }),
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Trim());
            if (_pause.IsPaused(_now()))
            {
                return null; // Hardcover refused us a moment ago; let the limit recover before asking again.
            }

            try
            {
                var client = _httpClientFactory.CreateClient("CadenceConfig");
                using var response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
                if ((int)response.StatusCode == 429)
                {
                    _pause.NoteRefused(_now());
                    _logger.LogWarning("CadenceConfig: Hardcover rate-limited us (429); pausing Hardcover reads for {Seconds} s.", (int)RateLimitPause.Hold.TotalSeconds);
                    return null;
                }

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("CadenceConfig: Hardcover returned {Status}.", (int)response.StatusCode);
                    return null;
                }

                return await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _logger.LogWarning(ex, "CadenceConfig: Hardcover request failed.");
                return null;
            }
        }

        private T? Parse<T>(Func<string, T?> parse, string body)
            where T : class
        {
            try
            {
                var result = parse(body);
                if (result == null)
                {
                    _logger.LogWarning("CadenceConfig: Hardcover answered without the expected data (GraphQL error?); falling back to Open Library.");
                }

                return result;
            }
            catch (JsonException ex)
            {
                _logger.LogWarning(ex, "CadenceConfig: Hardcover answered with something other than JSON.");
                return null;
            }
        }
    }
}
