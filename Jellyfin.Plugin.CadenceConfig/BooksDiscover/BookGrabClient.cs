using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.CadenceConfig.Configuration;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>
    /// Calls BookGrab over HTTP. BookGrab answers errors as JSON <c>{ error, code, hint }</c> with a 4xx/5xx
    /// status; those come back as <see cref="BookGrabStatus.Rejected"/> with the envelope intact, so the
    /// client can be told exactly what BookGrab said. Anything else that goes wrong — no network, a proxy
    /// error page, a timeout — is logged at Warning and reported as <see cref="BookGrabStatus.Unreachable"/>.
    /// </summary>
    public sealed class BookGrabClient : IBookGrabClient
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly Func<PluginConfiguration> _config;
        private readonly ILogger<BookGrabClient> _logger;

        /// <summary>Initializes a new instance of the <see cref="BookGrabClient"/> class.</summary>
        /// <param name="httpClientFactory">The Jellyfin-provided HTTP client factory.</param>
        /// <param name="config">Reads the current plugin configuration (BookGrab URL).</param>
        /// <param name="logger">The logger.</param>
        public BookGrabClient(IHttpClientFactory httpClientFactory, Func<PluginConfiguration> config, ILogger<BookGrabClient> logger)
        {
            _httpClientFactory = httpClientFactory;
            _config = config;
            _logger = logger;
        }

        /// <inheritdoc />
        public bool IsConfigured => BookGrabUpstream.IsValidBaseUrl(_config().BookGrabUrl);

        /// <inheritdoc />
        public async Task<BookGrabStatusResponse?> StatusAsync(CancellationToken cancellationToken)
        {
            if (!IsConfigured)
            {
                return null;
            }

            var url = BookGrabUpstream.StatusUrl(_config().BookGrabUrl);
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(BookGrabUpstream.StatusTimeout);
            var (body, _) = await SendAsync(request, timeout.Token).ConfigureAwait(false);
            return body == null ? null : Deserialize<BookGrabStatusResponse>(body, url);
        }

        /// <inheritdoc />
        public async Task<BookGrabSearchResult> SearchAsync(string query, CancellationToken cancellationToken)
        {
            if (!IsConfigured)
            {
                return BookGrabSearchResult.Unreachable();
            }

            var url = BookGrabUpstream.SearchUrl(_config().BookGrabUrl, query);
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            var (body, error) = await SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (error != null)
            {
                return BookGrabSearchResult.Rejected(error);
            }

            var page = body == null ? null : Deserialize<BookGrabSearchResponse>(body, url);
            return page?.Books == null ? BookGrabSearchResult.Unreachable() : BookGrabSearchResult.Ok(page.Books);
        }

        /// <inheritdoc />
        public async Task<BookGrabGrabResult> GrabAsync(GrabOrder order, CancellationToken cancellationToken)
        {
            if (!IsConfigured)
            {
                return BookGrabGrabResult.Unreachable();
            }

            var url = BookGrabUpstream.GrabUrl(_config().BookGrabUrl);
            using var request = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = JsonContent.Create(new
                {
                    downloadUrl = order.DownloadUrl,
                    source = order.Source,
                    category = "audiobook",
                    title = order.Title,
                    author = order.Author,
                    releaseTitle = order.ReleaseTitle,
                }),
            };
            var (body, error) = await SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (error != null)
            {
                return BookGrabGrabResult.Rejected(error);
            }

            var ack = body == null ? null : Deserialize<BookGrabGrabResponse>(body, url);
            return ack is { Success: true }
                ? BookGrabGrabResult.Ok(ack.Duplicate, ack.Message ?? string.Empty)
                : BookGrabGrabResult.Unreachable();
        }

        /// <summary>Sends the request: (body, null) on 2xx; (null, envelope) when BookGrab refused; (null, null) when unreachable.</summary>
        private async Task<(string? Body, BookGrabError? Error)> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            try
            {
                var client = _httpClientFactory.CreateClient("CadenceConfig");
                using var response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
                var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                if (response.IsSuccessStatusCode)
                {
                    return (body, null);
                }

                var error = Deserialize<BookGrabError>(body, request.RequestUri);
                if (error == null || string.IsNullOrWhiteSpace(error.Code))
                {
                    _logger.LogWarning("CadenceConfig: BookGrab answered {Status} without its error JSON at {Url}.", (int)response.StatusCode, request.RequestUri);
                    return (null, null);
                }

                _logger.LogWarning("CadenceConfig: BookGrab refused {Url}: {Code} {Error}", request.RequestUri, error.Code, error.Error);
                return (null, error);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or OperationCanceledException)
            {
                _logger.LogWarning(ex, "CadenceConfig: could not reach BookGrab at {Url}.", request.RequestUri);
                return (null, null);
            }
        }

        private T? Deserialize<T>(string body, Uri? url)
            where T : class
        {
            try
            {
                return JsonSerializer.Deserialize<T>(body);
            }
            catch (JsonException ex)
            {
                _logger.LogWarning(ex, "CadenceConfig: BookGrab at {Url} did not answer with JSON.", url);
                return null;
            }
        }
    }
}
