using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Metrics;
using Jellyfin.Plugin.CadenceConfig.Storyteller;
using Jellyfin.Plugin.CadenceConfig.Sync;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class MetricLabelsTests
    {
        [Fact]
        public void Lower_FlattensTheMemberName()
        {
            MetricLabels.Lower(UpstreamDependency.OpenLibrary).Should().Be("openlibrary");
            MetricLabels.Lower(UpstreamDependency.BookGrab).Should().Be("bookgrab");
            MetricLabels.Lower(LinkState.Unlinked).Should().Be("unlinked");
            MetricLabels.Lower(PutPositionOutcome.Conflict).Should().Be("conflict");
            MetricLabels.Lower(TaskRunOutcome.Cancelled).Should().Be("cancelled");
        }

        [Fact]
        public void Snake_SeparatesWords()
        {
            MetricLabels.Snake(UpstreamOutcome.ClientError).Should().Be("client_error");
            MetricLabels.Snake(UpstreamOutcome.Ok).Should().Be("ok");
            MetricLabels.Snake(SubscriptionFate.OwnerGone).Should().Be("owner_gone");
            MetricLabels.Snake(SubscriptionFate.Sync).Should().Be("sync");
        }
    }
}
