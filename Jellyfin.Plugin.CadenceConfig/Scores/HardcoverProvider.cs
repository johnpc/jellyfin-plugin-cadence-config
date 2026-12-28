using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Jellyfin.Plugin.CadenceConfig.Scores
{
    /// <summary>
    /// Hardcover's GraphQL search (<c>search(query, query_type: "book")</c>), which answers with the
    /// Typesense hit list the Hardcover site itself uses: each hit's <c>document</c> carries the book's
    /// title, author names, average <c>rating</c>, <c>ratings_count</c> and <c>slug</c>. Needs the
    /// admin's personal API token, which is read on every call (a dashboard change applies at once)
    /// and only ever travels from this server to api.hardcover.app.
    /// </summary>
    public sealed class HardcoverProvider : IScoreProvider
    {
        private const string Endpoint = "https://api.hardcover.app/v1/graphql";
        private const string Query = "query Cadence($q: String!) { search(query: $q, query_type: \"book\", per_page: 5) { results } }";

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly Func<string?> _token;

        /// <summary>Initializes a new instance of the <see cref="HardcoverProvider"/> class.</summary>
        /// <param name="httpClientFactory">The HTTP client factory (named client "CadenceConfig").</param>
        /// <param name="token">Supplies the currently configured API token (null/empty = not configured).</param>
        public HardcoverProvider(IHttpClientFactory httpClientFactory, Func<string?> token)
        {
            _httpClientFactory = httpClientFactory;
            _token = token;
        }

        /// <inheritdoc />
        public ScoreSource Source => ScoreSource.Hardcover;

        /// <inheritdoc />
        public bool IsConfigured => !string.IsNullOrWhiteSpace(_token());

        /// <summary>Reads the hits out of a Hardcover search response body. Public so it is tested against a recorded body.</summary>
        /// <param name="body">The GraphQL response JSON.</param>
        /// <returns>The candidates, in Hardcover's order.</returns>
        public static IReadOnlyList<ScoreCandidate> Parse(string body)
        {
            using var doc = JsonDocument.Parse(body);
            if (!doc.RootElement.TryGetProperty("data", out var data) || !data.TryGetProperty("search", out var search) || !search.TryGetProperty("results", out var results))
            {
                return Array.Empty<ScoreCandidate>();
            }

            // `results` is Typesense JSON ({found, hits:[{document}]}); some responses serialise it as a string.
            if (results.ValueKind == JsonValueKind.String)
            {
                using var inner = JsonDocument.Parse(results.GetString() ?? "{}");
                return Hits(inner.RootElement);
            }

            return Hits(results);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<ScoreCandidate>> SearchAsync(string title, string author, CancellationToken cancellationToken)
        {
            var token = _token();
            if (string.IsNullOrWhiteSpace(token))
            {
                return Array.Empty<ScoreCandidate>();
            }

            var q = string.IsNullOrWhiteSpace(author) ? title : $"{title} {author}";
            using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(Endpoint))
            {
                Content = JsonContent.Create(new { query = Query, variables = new { q } }),
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Trim());
            try
            {
                var client = _httpClientFactory.CreateClient("CadenceConfig");
                using var response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
                if (response.StatusCode == HttpStatusCode.TooManyRequests)
                {
                    throw new ScoreProviderException("Hardcover rate limit", response.Headers.RetryAfter?.Delta ?? TimeSpan.FromSeconds(60));
                }

                if (!response.IsSuccessStatusCode)
                {
                    throw new ScoreProviderException($"Hardcover returned {(int)response.StatusCode}");
                }

                return Parse(await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false));
            }
            catch (Exception ex) when (ex is HttpRequestException or JsonException || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
            {
                throw new ScoreProviderException("Hardcover request failed", ex);
            }
        }

        private static List<ScoreCandidate> Hits(JsonElement results)
        {
            var list = new List<ScoreCandidate>();
            if (results.ValueKind != JsonValueKind.Object || !results.TryGetProperty("hits", out var hits) || hits.ValueKind != JsonValueKind.Array)
            {
                return list;
            }

            foreach (var hit in hits.EnumerateArray())
            {
                var d = hit.TryGetProperty("document", out var document) ? document : hit;
                var title = Str(d, "title");
                if (title.Length == 0)
                {
                    continue;
                }

                var slug = Str(d, "slug");
                var (series, position) = Series(d);
                list.Add(new ScoreCandidate(
                    title,
                    Strings(d, "author_names"),
                    Num(d, "rating"),
                    (int)Math.Round(Num(d, "ratings_count") ?? 0),
                    slug.Length == 0 ? "https://hardcover.app" : $"https://hardcover.app/books/{slug}",
                    series,
                    position));
            }

            return list;
        }

        /// <summary>The book's series: <c>featured_series.series.name</c> + <c>position</c> when Hardcover features one, else the first of <c>series_names</c> with no position.</summary>
        private static (string? Name, double? Position) Series(JsonElement d)
        {
            if (d.TryGetProperty("featured_series", out var featured) && featured.ValueKind == JsonValueKind.Object
                && featured.TryGetProperty("series", out var series) && series.ValueKind == JsonValueKind.Object)
            {
                var name = Str(series, "name");
                if (name.Length > 0)
                {
                    return (name, Num(featured, "position"));
                }
            }

            var names = Strings(d, "series_names");
            return names.Count > 0 ? (names[0], null) : (null, null);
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
