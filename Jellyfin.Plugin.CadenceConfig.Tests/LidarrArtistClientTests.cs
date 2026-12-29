using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Configuration;
using Jellyfin.Plugin.CadenceConfig.Lidarr;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class LidarrArtistClientTests
    {
        private sealed class StubHandler : HttpMessageHandler
        {
            private readonly HttpStatusCode _status;
            private readonly string _body;

            public StubHandler(HttpStatusCode status, string body)
            {
                _status = status;
                _body = body;
            }

            public HttpRequestMessage? Last { get; private set; }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Last = request;
                return Task.FromResult(new HttpResponseMessage(_status)
                {
                    Content = new StringContent(_body, System.Text.Encoding.UTF8, "application/json"),
                });
            }
        }

        private static (LidarrArtistClient Client, StubHandler Handler) ClientFor(PluginConfiguration config, HttpStatusCode status, string body)
        {
            var handler = new StubHandler(status, body);
            var factory = Substitute.For<IHttpClientFactory>();
            factory.CreateClient(Arg.Any<string>()).Returns(_ => new HttpClient(handler));
            return (new LidarrArtistClient(factory, () => config, NullLogger<LidarrArtistClient>.Instance), handler);
        }

        private static PluginConfiguration Configured() => new() { LidarrUrl = "http://lidarr:8686/", LidarrApiKey = "secret" };

        [Fact]
        public async Task TrackedArtistNames_ReadsLidarrWithTheKeyAttachedServerSide()
        {
            var (client, handler) = ClientFor(
                Configured(),
                HttpStatusCode.OK,
                "[{\"id\":1,\"artistName\":\"Daft Punk\",\"monitored\":true},{\"id\":2,\"artistName\":\"Beyoncé\"},{\"id\":3}]");

            var names = await client.TrackedArtistNamesAsync(CancellationToken.None);

            names.Should().Equal("Daft Punk", "Beyoncé");
            handler.Last!.RequestUri!.ToString().Should().Be("http://lidarr:8686/api/v1/artist");
            handler.Last.Headers.GetValues("X-Api-Key").Should().ContainSingle().Which.Should().Be("secret");
        }

        [Theory]
        [InlineData("", "key")]
        [InlineData("not a url", "key")]
        [InlineData("http://lidarr:8686", " ")]
        public async Task TrackedArtistNames_NullWhenLidarrIsNotConfigured(string url, string key)
        {
            var (client, handler) = ClientFor(new PluginConfiguration { LidarrUrl = url, LidarrApiKey = key }, HttpStatusCode.OK, "[]");

            (await client.TrackedArtistNamesAsync(CancellationToken.None)).Should().BeNull();
            handler.Last.Should().BeNull("nothing is asked of an unconfigured Lidarr");
        }

        [Fact]
        public async Task TrackedArtistNames_NullWhenLidarrFails()
        {
            var (unauthorized, _) = ClientFor(Configured(), HttpStatusCode.Unauthorized, "{}");
            (await unauthorized.TrackedArtistNamesAsync(CancellationToken.None)).Should().BeNull();

            var (garbage, _) = ClientFor(Configured(), HttpStatusCode.OK, "<html>");
            (await garbage.TrackedArtistNamesAsync(CancellationToken.None)).Should().BeNull();
        }

        [Fact]
        public async Task TrackedArtistNames_EmptyListWhenLidarrTracksNothing()
        {
            var (client, _) = ClientFor(Configured(), HttpStatusCode.OK, "[]");
            (await client.TrackedArtistNamesAsync(CancellationToken.None)).Should().BeEmpty();
        }
    }
}
