using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Plugin.CadenceConfig.AppleMusic;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    /// <summary>A canned Apple Music API with a throwaway signing key generated per test.</summary>
    internal sealed class AppleMusicFixture : HttpMessageHandler
    {
        public AppleMusicFixture()
        {
            using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            PublicKey = key.ExportSubjectPublicKeyInfo();
            Credentials = new AppleMusicCredentials("TEAM", "KEY", key.ExportPkcs8PrivateKeyPem(), "us");
        }

        public AppleMusicCredentials Credentials { get; set; }

        public byte[] PublicKey { get; }

        public DateTimeOffset Now { get; set; } = DateTimeOffset.FromUnixTimeSeconds(1_800_000_000);

        /// <summary>Response bodies by path and query; anything else is a 404.</summary>
        public Dictionary<string, string> Bodies { get; } = new(StringComparer.Ordinal);

        public List<HttpRequestMessage> Requests { get; } = new();

        public bool Offline { get; set; }

        public AppleMusicApi Api()
        {
            var factory = Substitute.For<IHttpClientFactory>();
            factory.CreateClient(Arg.Any<string>()).Returns(_ => new HttpClient(this, disposeHandler: false));
            return new AppleMusicApi(factory, () => Credentials, () => Now, NullLogger<AppleMusicApi>.Instance);
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            if (Offline)
            {
                throw new HttpRequestException("offline");
            }

            return Task.FromResult(Bodies.TryGetValue(request.RequestUri!.PathAndQuery, out var body)
                ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) }
                : new HttpResponseMessage(HttpStatusCode.NotFound));
        }
    }
}
