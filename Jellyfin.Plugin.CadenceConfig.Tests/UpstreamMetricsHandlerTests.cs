using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Configuration;
using Jellyfin.Plugin.CadenceConfig.Metrics;
using Jellyfin.Plugin.CadenceConfig.Registration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class UpstreamMetricsHandlerTests
    {
        private static readonly PluginConfiguration Config = new() { LidarrUrl = "http://lidarr:8686" };

        private sealed class Socket : HttpMessageHandler
        {
            public Func<HttpRequestMessage, HttpResponseMessage> Answer { get; set; } = _ => new HttpResponseMessage(HttpStatusCode.OK);

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
                Task.FromResult(Answer(request));
        }

        private static (HttpClient Client, MetricsRegistry Metrics, Socket Socket) Wire()
        {
            var socket = new Socket();
            var metrics = new MetricsRegistry(CadenceMetrics.All);
            var handler = new UpstreamMetricsHandler(metrics, () => Config) { InnerHandler = socket };
            return (new HttpClient(handler), metrics, socket);
        }

        [Fact]
        public async Task ARequestToDeezer_IncrementsTheCounter_AndObservesItsDuration()
        {
            var (client, metrics, _) = Wire();

            using var response = await client.GetAsync(new Uri("https://api.deezer.com/playlist/1"));

            response.StatusCode.Should().Be(HttpStatusCode.OK, "the response passes through untouched");
            var text = metrics.Render();
            text.Should().Contain("cadence_upstream_requests_total{dependency=\"deezer\",outcome=\"ok\"} 1\n")
                .And.Contain("cadence_upstream_request_duration_seconds_count{dependency=\"deezer\"} 1\n")
                .And.Contain("cadence_upstream_request_duration_seconds_bucket{dependency=\"deezer\",le=\"30\"} 1\n");
        }

        [Fact]
        public async Task StatusCodes_AreClassified_PerConfiguredDependency()
        {
            var (client, metrics, socket) = Wire();

            socket.Answer = _ => new HttpResponseMessage(HttpStatusCode.NotFound);
            using var notFound = await client.GetAsync(new Uri("http://lidarr:8686/api/v1/artist"));
            socket.Answer = _ => new HttpResponseMessage(HttpStatusCode.BadGateway);
            using var bad = await client.GetAsync(new Uri("http://lidarr:8686/api/v1/artist"));

            metrics.Render().Should().Contain("cadence_upstream_requests_total{dependency=\"lidarr\",outcome=\"client_error\"} 1\n")
                .And.Contain("cadence_upstream_requests_total{dependency=\"lidarr\",outcome=\"server_error\"} 1\n");
        }

        [Fact]
        public async Task Failures_AreCountedThenRethrownUnchanged()
        {
            var (client, metrics, socket) = Wire();

            socket.Answer = _ => throw new HttpRequestException("connection refused");
            await client.Invoking(c => c.GetAsync(new Uri("https://openlibrary.org/search.json"))).Should().ThrowAsync<HttpRequestException>().WithMessage("connection refused");

            socket.Answer = _ => throw new TaskCanceledException("timed out");
            await client.Invoking(c => c.GetAsync(new Uri("https://unknown.example/"))).Should().ThrowAsync<TaskCanceledException>();

            metrics.Render().Should().Contain("cadence_upstream_requests_total{dependency=\"openlibrary\",outcome=\"network_error\"} 1\n")
                .And.Contain("cadence_upstream_requests_total{dependency=\"other\",outcome=\"timeout\"} 1\n")
                .And.Contain("cadence_upstream_request_duration_seconds_count{dependency=\"other\"} 1\n");
        }

        [Fact]
        public async Task TheNamedClient_CarriesTheHandler_WhenMetricsAreOn()
        {
            var socket = new Socket();
            var metrics = new MetricsRegistry(CadenceMetrics.All);
            var services = new ServiceCollection();
            CadenceHttpClient.Register(services, metrics, () => Config).ConfigurePrimaryHttpMessageHandler(() => socket);
            using var provider = services.BuildServiceProvider();

            var client = provider.GetRequiredService<IHttpClientFactory>().CreateClient(CadenceHttpClient.Name);
            using var response = await client.GetAsync(new Uri("https://api.deezer.com/chart/0/playlists"));

            CadenceHttpClient.Name.Should().Be("CadenceConfig", "every upstream client asks the factory for this name");
            client.Timeout.Should().Be(TimeSpan.FromSeconds(30));
            client.DefaultRequestHeaders.UserAgent.ToString().Should().StartWith("Jellyfin-CadenceConfig/1.0");
            metrics.Render().Should().Contain("cadence_upstream_requests_total{dependency=\"deezer\",outcome=\"ok\"} 1\n");
        }

        [Fact]
        public async Task TheNamedClient_HasNoHandler_WhenMetricsAreOff()
        {
            var socket = new Socket();
            var services = new ServiceCollection();
            CadenceHttpClient.Register(services, NullMetrics.Instance, () => Config).ConfigurePrimaryHttpMessageHandler(() => socket);
            using var provider = services.BuildServiceProvider();

            var client = provider.GetRequiredService<IHttpClientFactory>().CreateClient(CadenceHttpClient.Name);
            using var response = await client.GetAsync(new Uri("https://api.deezer.com/chart/0/playlists"));

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            provider.GetService<UpstreamMetricsHandler>().Should().BeNull("nothing is collected when the gate is off");
        }
    }
}
