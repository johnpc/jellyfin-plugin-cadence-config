using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.CadenceConfig.AppleMusic
{
    /// <summary>
    /// Authenticated GETs against the Apple Music catalog. Credentials are read on every call, so a change
    /// on the configuration page applies without a restart. Failures are logged and return null.
    /// </summary>
    public sealed class AppleMusicApi
    {
        private const string ApiRoot = "https://api.music.apple.com";
        private static readonly TimeSpan TokenLifetime = TimeSpan.FromHours(12);
        private static readonly TimeSpan RenewBefore = TimeSpan.FromHours(1);
        private static readonly TimeSpan ClockSkew = TimeSpan.FromMinutes(1);

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly Func<AppleMusicCredentials> _credentials;
        private readonly Func<DateTimeOffset> _clock;
        private readonly ILogger<AppleMusicApi> _logger;
        private CachedToken? _token;

        /// <summary>Initializes a new instance of the <see cref="AppleMusicApi"/> class.</summary>
        /// <param name="httpClientFactory">The HTTP client factory (named client "CadenceConfig").</param>
        /// <param name="credentials">Supplies the currently configured credentials.</param>
        /// <param name="clock">Supplies the current time.</param>
        /// <param name="logger">The logger.</param>
        public AppleMusicApi(
            IHttpClientFactory httpClientFactory,
            Func<AppleMusicCredentials> credentials,
            Func<DateTimeOffset> clock,
            ILogger<AppleMusicApi> logger)
        {
            _httpClientFactory = httpClientFactory;
            _credentials = credentials;
            _clock = clock;
            _logger = logger;
        }

        /// <summary>Gets a value indicating whether the admin has entered credentials.</summary>
        public bool IsConfigured => _credentials().IsComplete;

        /// <summary>Reads a path inside the configured storefront's catalog.</summary>
        /// <param name="path">The path after <c>/v1/catalog/{storefront}/</c>.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The response body, or null when the request could not be made or failed.</returns>
        public Task<string?> GetCatalogAsync(string path, CancellationToken cancellationToken) =>
            GetAsync($"/v1/catalog/{Uri.EscapeDataString(_credentials().Storefront)}/{path}", cancellationToken);

        /// <summary>Reads an absolute API path, such as the <c>next</c> path of a paged response.</summary>
        /// <param name="path">The path, starting with <c>/v1/</c>.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The response body, or null when the request could not be made or failed.</returns>
        public async Task<string?> GetAsync(string path, CancellationToken cancellationToken)
        {
            var token = CurrentToken();
            if (token == null)
            {
                return null;
            }

            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(ApiRoot + path));
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                var client = _httpClientFactory.CreateClient("CadenceConfig");
                using var response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Apple Music returned {Status} for {Path}.", (int)response.StatusCode, path);
                    return null;
                }

                return await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning(ex, "Apple Music request failed for {Path}.", path);
                return null;
            }
        }

        private string? CurrentToken()
        {
            var credentials = _credentials();
            if (!credentials.IsComplete)
            {
                return null;
            }

            var now = _clock();
            var cached = _token;
            if (cached != null && cached.Credentials == credentials && cached.Expiry - RenewBefore > now)
            {
                return cached.Value;
            }

            try
            {
                var expiry = now + TokenLifetime;
                var value = AppleMusicToken.Create(credentials, now - ClockSkew, expiry);
                _token = new CachedToken(credentials, value, expiry);
                return value;
            }
            catch (Exception ex) when (ex is FormatException or CryptographicException)
            {
                _logger.LogWarning(ex, "The Apple Music private key could not be read. Paste the whole .p8 file on the plugin's configuration page.");
                return null;
            }
        }

        private sealed record CachedToken(AppleMusicCredentials Credentials, string Value, DateTimeOffset Expiry);
    }
}
