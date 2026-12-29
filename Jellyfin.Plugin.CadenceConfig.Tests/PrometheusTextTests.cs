using System;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Metrics;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class PrometheusTextTests
    {
        [Theory]
        [InlineData(1, "1")]
        [InlineData(0.05, "0.05")]
        [InlineData(1234567890, "1234567890")]
        [InlineData(2.5, "2.5")]
        [InlineData(double.PositiveInfinity, "+Inf")]
        [InlineData(double.NegativeInfinity, "-Inf")]
        [InlineData(double.NaN, "NaN")]
        public void FormatValue_IsInvariantAndRoundTrips(double value, string expected)
        {
            PrometheusText.FormatValue(value).Should().Be(expected);
        }

        [Fact]
        public void Labels_RenderNothingWithoutLabels_AndAppendTheExtraOne()
        {
            PrometheusText.Labels(Array.Empty<string>(), Array.Empty<string>()).Should().BeEmpty();
            PrometheusText.Labels(Array.Empty<string>(), Array.Empty<string>(), "le", "+Inf").Should().Be("{le=\"+Inf\"}");
            PrometheusText.Labels(new[] { "a", "b" }, new[] { "1", "2" }).Should().Be("{a=\"1\",b=\"2\"}");
            PrometheusText.Labels(new[] { "a" }, new[] { "1" }, "le", "0.5").Should().Be("{a=\"1\",le=\"0.5\"}");
        }

        [Fact]
        public void Escaping_FollowsTheExpositionFormat()
        {
            PrometheusText.EscapeLabelValue("a\\b\"c\nd").Should().Be("a\\\\b\\\"c\\nd");
            PrometheusText.EscapeHelp("line\\one\ntwo \"quoted\"").Should().Be("line\\\\one\\ntwo \"quoted\"");
            PrometheusText.TypeName(MetricType.Counter).Should().Be("counter");
            PrometheusText.TypeName(MetricType.Gauge).Should().Be("gauge");
            PrometheusText.TypeName(MetricType.Histogram).Should().Be("histogram");
            PrometheusText.ContentType.Should().Be("text/plain; version=0.0.4; charset=utf-8");
        }
    }
}
