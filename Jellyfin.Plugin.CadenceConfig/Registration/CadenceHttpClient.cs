using System;
using Jellyfin.Plugin.CadenceConfig.Configuration;
using Jellyfin.Plugin.CadenceConfig.Metrics;
using Microsoft.Extensions.DependencyInjection;

namespace Jellyfin.Plugin.CadenceConfig.Registration
{
    /// <summary>
    /// Registers the named "CadenceConfig" <see cref="System.Net.Http.HttpClient"/> every upstream call goes
    /// through — Lidarr, Deezer, Apple Music, BookGrab, Hardcover, Open Library, Storyteller, Music Grabber —
    /// and, when metrics are on, the one <see cref="UpstreamMetricsHandler"/> that counts them all. Kept
    /// apart from the registrator so a test can build the real pipeline against a fake socket.
    /// </summary>
    public static class CadenceHttpClient
    {
        /// <summary>The client name callers pass to <c>IHttpClientFactory.CreateClient</c>.</summary>
        public const string Name = "CadenceConfig";

        /// <summary>Adds the named client (30 s timeout, plugin User-Agent) and its metrics handler.</summary>
        /// <param name="services">The service collection.</param>
        /// <param name="metrics">The metrics sink; the handler is only added when it is enabled.</param>
        /// <param name="config">Reads the current plugin configuration (for host classification).</param>
        /// <returns>The client builder, for a test to swap the primary handler.</returns>
        public static IHttpClientBuilder Register(IServiceCollection services, IMetrics metrics, Func<PluginConfiguration> config)
        {
            ArgumentNullException.ThrowIfNull(metrics);
            var builder = services.AddHttpClient(Name, client =>
            {
                client.Timeout = TimeSpan.FromSeconds(30);
                client.DefaultRequestHeaders.UserAgent.ParseAdd("Jellyfin-CadenceConfig/1.0 (+https://github.com/johnpc/jellyfin-plugin-cadence-config)");
            });

            if (metrics.Enabled)
            {
                services.AddTransient(_ => new UpstreamMetricsHandler(metrics, config));
                builder.AddHttpMessageHandler<UpstreamMetricsHandler>();
            }

            return builder;
        }
    }
}
