using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>
    /// Open Library (openlibrary.org, no key) as a <see cref="IBookCatalog"/>: the weekly trending list,
    /// free-text search, an author's newest works and a single work. The fallback behind Hardcover. Every
    /// failure — network, non-2xx, bad JSON — is logged at Warning and answered as null. No popular-new list.
    /// </summary>
    public sealed class OpenLibraryCatalog : IBookCatalog
    {
        private const string Root = "https://openlibrary.org";
        private const string Fields = "key,title,author_name,cover_i,first_publish_year";

        private static readonly Regex WorkKeyPattern = new(@"^OL\d+W$", RegexOptions.CultureInvariant | RegexOptions.Compiled);

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<OpenLibraryCatalog> _logger;

        /// <summary>Initializes a new instance of the <see cref="OpenLibraryCatalog"/> class.</summary>
        /// <param name="httpClientFactory">The HTTP client factory (named client "CadenceConfig", which carries the plugin's User-Agent as Open Library asks).</param>
        /// <param name="logger">The logger.</param>
        public OpenLibraryCatalog(IHttpClientFactory httpClientFactory, ILogger<OpenLibraryCatalog> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        /// <summary>Whether a key is a bare Open Library work key (<c>OL</c>, digits, <c>W</c>) — anything else is never put in a URL.</summary>
        /// <param name="key">The key.</param>
        /// <returns>True for a work key.</returns>
        public static bool IsWorkKey(string? key) => key != null && WorkKeyPattern.IsMatch(key);

        /// <inheritdoc />
        public Task<IReadOnlyList<CatalogBook>?> TrendingAsync(CancellationToken cancellationToken) =>
            ListAsync($"{Root}/trending/weekly.json?limit=30", "works", cancellationToken);

        /// <inheritdoc />
        public Task<IReadOnlyList<CatalogBook>?> PopularNewAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CatalogBook>?>(null);

        /// <inheritdoc />
        public Task<IReadOnlyList<CatalogBook>?> SearchAsync(string query, CancellationToken cancellationToken) =>
            ListAsync($"{Root}/search.json?q={Uri.EscapeDataString(query)}&limit=20&fields={Fields}", "docs", cancellationToken);

        /// <inheritdoc />
        public Task<IReadOnlyList<CatalogBook>?> ByAuthorAsync(string author, CancellationToken cancellationToken) =>
            ListAsync($"{Root}/search.json?author={Uri.EscapeDataString(author)}&sort=new&limit=6&fields={Fields}", "docs", cancellationToken);

        /// <inheritdoc />
        public async Task<CatalogBook?> GetAsync(string id, CancellationToken cancellationToken)
        {
            if (!IsWorkKey(id))
            {
                return null;
            }

            var body = await FetchAsync($"{Root}/works/{id}.json", cancellationToken).ConfigureAwait(false);
            var work = body == null ? null : Parse(() => OpenLibraryWorkParser.ParseWork(body, id), id);
            if (work == null)
            {
                return null;
            }

            // works/{key}.json names authors by key only; the search entry for the same key carries the name, cover and year.
            var hits = await ListAsync($"{Root}/search.json?q={Uri.EscapeDataString("key:/works/" + id)}&limit=1&fields={Fields}", "docs", cancellationToken).ConfigureAwait(false);
            if (hits is { Count: > 0 })
            {
                work.Author = hits[0].Author;
                work.CoverUrl ??= hits[0].CoverUrl;
                work.Year = hits[0].Year;
            }

            return work;
        }

        private async Task<IReadOnlyList<CatalogBook>?> ListAsync(string url, string listField, CancellationToken cancellationToken)
        {
            var body = await FetchAsync(url, cancellationToken).ConfigureAwait(false);
            return body == null ? null : Parse(() => OpenLibraryWorkParser.ParseList(body, listField), url);
        }

        private async Task<string?> FetchAsync(string url, CancellationToken cancellationToken)
        {
            try
            {
                var client = _httpClientFactory.CreateClient("CadenceConfig");
                using var response = await client.GetAsync(new Uri(url), cancellationToken).ConfigureAwait(false);
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("CadenceConfig: Open Library returned {Status} for {Url}.", (int)response.StatusCode, url);
                    return null;
                }

                return await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _logger.LogWarning(ex, "CadenceConfig: Open Library request to {Url} failed.", url);
                return null;
            }
        }

        private T? Parse<T>(Func<T?> parse, string what)
            where T : class
        {
            try
            {
                return parse();
            }
            catch (JsonException ex)
            {
                _logger.LogWarning(ex, "CadenceConfig: Open Library answered {What} with something other than JSON.", what);
                return null;
            }
        }
    }
}
