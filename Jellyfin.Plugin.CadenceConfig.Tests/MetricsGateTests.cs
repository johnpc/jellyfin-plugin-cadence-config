using System;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Metrics;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class MetricsGateTests
    {
        [Theory]
        [InlineData("true")]
        [InlineData("TRUE")]
        [InlineData(" True ")]
        [InlineData("1")]
        [InlineData("yes")]
        [InlineData("on")]
        public void IsEnabled_ForTheUsualSpellingsOfOn(string raw)
        {
            MetricsGate.IsEnabled(raw).Should().BeTrue();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("false")]
        [InlineData("0")]
        [InlineData("off")]
        [InlineData("enabled")]
        [InlineData("  ")]
        public void IsDisabled_WhenUnsetOrAnythingElse(string? raw)
        {
            MetricsGate.IsEnabled(raw).Should().BeFalse();
        }

        [Fact]
        public void TheVariableName_IsTheContractsName()
        {
            MetricsGate.Variable.Should().Be("CADENCE_METRICS_ENABLED");
        }

        [Fact]
        public void Factory_GivesTheNoOpWhenOff_AndARegistryWithBuildInfoWhenOn()
        {
            var off = MetricsFactory.Create(false, new Version(1, 2, 3, 4));
            off.Should().BeSameAs(NullMetrics.Instance);
            off.Enabled.Should().BeFalse();
            off.Increment("anything", "goes");
            off.Add("anything", 2, "goes");
            off.SetGauge("anything", 2);
            off.Observe("anything", 2);
            off.Render().Should().BeEmpty();

            var on = MetricsFactory.Create(true, new Version(1, 2, 3, 4));
            on.Enabled.Should().BeTrue();
            on.Render().Should().Contain("cadence_build_info{version=\"1.2.3.4\"} 1\n");

            MetricsFactory.Create(true, null).Render().Should().Contain("cadence_build_info{version=\"unknown\"} 1\n");
        }
    }
}
