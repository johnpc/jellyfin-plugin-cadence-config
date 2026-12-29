using System;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Metrics;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class MetricsRegistryTests
    {
        private static readonly MetricDescriptor Hits = MetricDescriptor.Counter("hits_total", "Hits.", "kind");
        private static readonly MetricDescriptor Temp = MetricDescriptor.Gauge("temp_celsius", "Room temperature.");
        private static readonly MetricDescriptor Latency = MetricDescriptor.Histogram("latency_seconds", "Latency.", new[] { 0.1, 1.0 }, "dep");

        private static MetricsRegistry Registry() => new(new[] { Hits, Temp, Latency });

        [Fact]
        public void Renders_HelpAndType_ForEveryDescriptor_EvenWithoutSamples()
        {
            var text = Registry().Render();

            text.Should().Be(
                "# HELP hits_total Hits.\n# TYPE hits_total counter\n"
                + "# HELP temp_celsius Room temperature.\n# TYPE temp_celsius gauge\n"
                + "# HELP latency_seconds Latency.\n# TYPE latency_seconds histogram\n");
        }

        [Fact]
        public void Counters_Accumulate_PerLabelSet_AndRenderSortedByLabels()
        {
            var registry = Registry();
            registry.Increment("hits_total", "b");
            registry.Increment("hits_total", "a");
            registry.Add("hits_total", 2.5, "a");
            registry.Add("hits_total", 0, "a");

            registry.Render().Should().Contain("hits_total{kind=\"a\"} 3.5\nhits_total{kind=\"b\"} 1\n");
        }

        [Fact]
        public void Gauges_TakeTheLatestValue_AndUnlabelledSamplesHaveNoBraces()
        {
            var registry = Registry();
            registry.SetGauge("temp_celsius", 21.5);
            registry.SetGauge("temp_celsius", 19);

            registry.Render().Should().Contain("# TYPE temp_celsius gauge\ntemp_celsius 19\n");
        }

        [Fact]
        public void Histograms_RenderCumulativeBuckets_PlusInf_Sum_AndCount()
        {
            var registry = Registry();
            registry.Observe("latency_seconds", 0.05, "deezer");
            registry.Observe("latency_seconds", 0.5, "deezer");
            registry.Observe("latency_seconds", 7, "deezer");

            registry.Render().Should().Contain(
                "latency_seconds_bucket{dep=\"deezer\",le=\"0.1\"} 1\n"
                + "latency_seconds_bucket{dep=\"deezer\",le=\"1\"} 2\n"
                + "latency_seconds_bucket{dep=\"deezer\",le=\"+Inf\"} 3\n"
                + "latency_seconds_sum{dep=\"deezer\"} 7.55\n"
                + "latency_seconds_count{dep=\"deezer\"} 3\n");
        }

        [Fact]
        public void LabelValues_AreEscaped()
        {
            var registry = Registry();
            registry.Increment("hits_total", "say \"hi\"\\\n");

            registry.Render().Should().Contain("hits_total{kind=\"say \\\"hi\\\"\\\\\\n\"} 1\n");
        }

        [Fact]
        public void RefusesWhatItWasNotToldAbout()
        {
            var registry = Registry();

            registry.Invoking(r => r.Increment("nope_total")).Should().Throw<ArgumentException>().WithMessage("*Unknown metric*");
            registry.Invoking(r => r.Increment("temp_celsius")).Should().Throw<InvalidOperationException>().WithMessage("*Gauge, not a Counter*");
            registry.Invoking(r => r.SetGauge("hits_total", 1, "a")).Should().Throw<InvalidOperationException>();
            registry.Invoking(r => r.Observe("hits_total", 1, "a")).Should().Throw<InvalidOperationException>();
            registry.Invoking(r => r.Increment("hits_total")).Should().Throw<ArgumentException>().WithMessage("*takes 1 label(s), got 0*");
            registry.Invoking(r => r.Add("hits_total", -1, "a")).Should().Throw<ArgumentOutOfRangeException>();
        }

        [Fact]
        public void IsEnabled_AndConcurrentIncrementsAreNotLost()
        {
            var registry = Registry();
            registry.Enabled.Should().BeTrue();

            Parallel.For(0, 2000, _ => registry.Increment("hits_total", "x"));
            Parallel.For(0, 500, _ => registry.Observe("latency_seconds", 0.01, "d"));

            registry.Render().Should().Contain("hits_total{kind=\"x\"} 2000\n").And.Contain("latency_seconds_count{dep=\"d\"} 500\n");
        }

        [Fact]
        public void TheCatalog_HasUniqueNames_AndRendersEveryContractMetric()
        {
            CadenceMetrics.All.Select(d => d.Name).Should().OnlyHaveUniqueItems();
            CadenceMetrics.All.Should().OnlyContain(d => d.Name.StartsWith("cadence_", StringComparison.Ordinal));
            CadenceMetrics.All.Where(d => d.Type == MetricType.Counter).Should().OnlyContain(d => d.Name.EndsWith("_total", StringComparison.Ordinal));

            var text = new MetricsRegistry(CadenceMetrics.All).Render();
            foreach (var name in new[]
            {
                "cadence_build_info", "cadence_upstream_requests_total", "cadence_upstream_request_duration_seconds", "cadence_task_runs_total",
                "cadence_task_last_success_timestamp_seconds", "cadence_task_last_duration_seconds", "cadence_deezer_subscriptions",
                "cadence_deezer_sync_tracks_total", "cadence_deezer_imports_total", "cadence_lidarr_requests_total", "cadence_lidarr_tracked_artists",
                "cadence_book_grabs_total", "cadence_books_in_library", "cadence_storyteller_links", "cadence_storyteller_position_pushes_total",
                "cadence_score_refreshes_total", "cadence_ratings_total", "cadence_playlist_covers_generated_total", "cadence_client_events_total",
            })
            {
                text.Should().Contain($"# TYPE {name} ");
            }

            CadenceMetrics.UpstreamBuckets.Should().Equal(0.05, 0.1, 0.25, 0.5, 1, 2.5, 5, 10, 30);
        }

        [Fact]
        public void Descriptors_RefuseAHistogramWithoutBuckets()
        {
            FluentActions.Invoking(() => MetricDescriptor.Histogram("x", "h", Array.Empty<double>())).Should().Throw<ArgumentException>();
        }
    }
}
