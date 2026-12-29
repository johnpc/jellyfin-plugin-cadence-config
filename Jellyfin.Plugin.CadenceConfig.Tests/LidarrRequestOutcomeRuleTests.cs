using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Metrics;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class LidarrRequestOutcomeRuleTests
    {
        [Theory]
        [InlineData(200, LidarrRequestOutcome.Ok)]
        [InlineData(201, LidarrRequestOutcome.Ok)]
        [InlineData(400, LidarrRequestOutcome.Error)]
        [InlineData(500, LidarrRequestOutcome.Error)]
        public void FromStatus_OkBelow400(int status, LidarrRequestOutcome expected)
        {
            LidarrRequestOutcomeRule.FromStatus(status).Should().Be(expected);
        }

        [Fact]
        public void Record_CountsByOutcome()
        {
            var metrics = new MetricsRegistry(CadenceMetrics.All);

            LidarrRequestOutcomeRule.Record(metrics, LidarrRequestOutcome.Ok);
            LidarrRequestOutcomeRule.Record(metrics, LidarrRequestOutcome.Rejected);
            LidarrRequestOutcomeRule.Record(metrics, LidarrRequestOutcome.Rejected);
            LidarrRequestOutcomeRule.Record(metrics, LidarrRequestOutcome.Error);

            var text = metrics.Render();
            text.Should().Contain("cadence_lidarr_requests_total{outcome=\"ok\"} 1\n")
                .And.Contain("cadence_lidarr_requests_total{outcome=\"rejected\"} 2\n")
                .And.Contain("cadence_lidarr_requests_total{outcome=\"error\"} 1\n");
        }
    }
}
