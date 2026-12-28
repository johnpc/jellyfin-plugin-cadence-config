using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Jellyfin.Plugin.CadenceConfig.Scores
{
    /// <summary>
    /// Open Library's search API (<c>/search.json?title=&amp;author=</c>), which needs no key and returns
    /// each work's <c>ratings_average</c> and <c>ratings_count</c>. The fallback when Hardcover has no token
    /// or no confident match. Open Library asks clients to identify themselves and go easy — the named
    /// HTTP client carries the plugin's User-Agent and the resolver spaces requests out.
    /// </summary>
    public sealed class OpenLibraryProvider : IScoreProvider
    {
        private const string Root = "https://openlibrary.org";
        private const string Fields = "key,title,author_name,ratings_average,ratings_count,first_publish_year";

        private readonly IHttpClientFactory _httpClientFactory;

        /// <summary>Initializes a new instance of the <see cref="OpenLibraryProvider"/> class.</summary>
        /// <param name="httpClientFactory">The HTTP client factory (named client "CadenceConfig").</param>
        public OpenLibraryProvider(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        /// <inheritdoc />
        public ScoreSource Source => ScoreSource.OpenLibrary;

        /// <inheritdoc />
        public bool IsConfigured => true;

        /// <summary>The search URL for a title/author pair. Public so the shape is tested.</summary>
        /// <param name="title">The library title.</param>
        /// <param name="author">The library author, or empty.</param>
        /// <returns>The URL.</returns>
        public static Uri SearchUrl(string title, string author)
        {
            var q = $"{Root}/search.json?title={Uri.EscapeDataString(title)}&fields={Fields}&limit=5";
            if (!string.IsNullOrWhiteSpace(author))
            {
                q += $"&author={Uri.EscapeDataString(author)}";
            }

            return new Uri(q);
        }

        /// <summary>Reads the works out of a search response body. Public so it is tested against a recorded body.</summary>
        /// <param name="body">The JSON.</param>
        /// <returns>The candidates in Open Library's order.</returns>
        public static IReadOnlyList<ScoreCandidate> Parse(string body)
        {
            var list = new List<ScoreCandidate>();
            using var doc = JsonDocument.Parse(body);
            if (!doc.RootElement.TryGetProperty("docs", out var docs) || docs.ValueKind != JsonValueKind.Array)
            {
                return list;
            }

            foreach (var d in docs.EnumerateArray())
            {
                var title = Str(d, "title");
                if (title.Length == 0)
                {
                    continue;
                }

                var key = Str(d, "key");
                list.Add(new ScoreCandidate(
                    title,
                    Strings(d, "author_name"),
                    Num(d, "ratings_average"),
                    (int)Math.Round(Num(d, "ratings_count") ?? 0),
                    key.Length == 0 ? Root : Root + key));
            }

            return list;
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<ScoreCandidate>> SearchAsync(string title, string author, CancellationToken cancellationToken)
        {
            try
            {
                var client = _httpClientFactory.CreateClient("CadenceConfig");
                using var response = await client.GetAsync(SearchUrl(title, author), cancellationToken).ConfigureAwait(false);
                if (response.StatusCode == HttpStatusCode.TooManyRequests)
                {
                    throw new ScoreProviderException("Open Library rate limit", response.Headers.RetryAfter?.Delta ?? TimeSpan.FromSeconds(60));
                }

                if (!response.IsSuccessStatusCode)
                {
                    throw new ScoreProviderException($"Open Library returned {(int)response.StatusCode}");
                }

                return Parse(await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false));
            }
            catch (Exception ex) when (ex is HttpRequestException or JsonException || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
            {
                throw new ScoreProviderException("Open Library request failed", ex);
            }
        }

        private static string Str(JsonElement e, string name) =>
            e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? string.Empty : string.Empty;

        private static double? Num(JsonElement e, string name) =>
            e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : null;

        private static List<string> Strings(JsonElement e, string name)
        {
            var list = new List<string>();
            if (e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in v.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.String && item.GetString() is { Length: > 0 } s)
                    {
                        list.Add(s);
                    }
                }
            }

            return list;
        }
    }
}
