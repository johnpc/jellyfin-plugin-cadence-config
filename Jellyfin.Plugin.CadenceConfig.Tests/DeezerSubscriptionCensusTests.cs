using System;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Metrics;
using Jellyfin.Plugin.CadenceConfig.Sync;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class DeezerSubscriptionCensusTests
    {
        [Fact]
        public void Counts_EveryFate_ZeroIncluded()
        {
            var counts = DeezerSubscriptionCensus.Count(new[] { SubscriptionFate.Sync, SubscriptionFate.Sync, SubscriptionFate.PlaylistGone });

            counts[SubscriptionFate.Sync].Should().Be(2);
            counts[SubscriptionFate.PlaylistGone].Should().Be(1);
            counts[SubscriptionFate.OwnerGone].Should().Be(0);
        }

        [Fact]
        public void Record_SetsTheGauge_WithSnakeCaseStatuses()
        {
            var metrics = new MetricsRegistry(CadenceMetrics.All);

            DeezerSubscriptionCensus.Record(metrics, new[] { SubscriptionFate.OwnerGone });
            DeezerSubscriptionCensus.Record(metrics, Array.Empty<SubscriptionFate>());

            var text = metrics.Render();
            text.Should().Contain("cadence_deezer_subscriptions{status=\"owner_gone\"} 0\n", "a gauge reflects the latest run")
                .And.Contain("cadence_deezer_subscriptions{status=\"playlist_gone\"} 0\n")
                .And.Contain("cadence_deezer_subscriptions{status=\"sync\"} 0\n");
        }
    }
}
