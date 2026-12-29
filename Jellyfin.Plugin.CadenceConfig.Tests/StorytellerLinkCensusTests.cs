using System;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Configuration;
using Jellyfin.Plugin.CadenceConfig.Metrics;
using Jellyfin.Plugin.CadenceConfig.Storyteller;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class StorytellerLinkCensusTests
    {
        private static readonly Guid Alice = Guid.NewGuid();
        private static readonly Guid Bob = Guid.NewGuid();
        private static readonly Guid Carol = Guid.NewGuid();

        [Fact]
        public void Counts_EveryState_ZeroIncluded()
        {
            var config = new PluginConfiguration
            {
                StorytellerUrl = "http://storyteller:8001",
                StorytellerLinks = new[] { new StorytellerLink { JellyfinUserId = Alice, Token = "t" }, new StorytellerLink { JellyfinUserId = Bob, Token = string.Empty } },
            };

            var counts = StorytellerLinkCensus.Count(config, new[] { Alice, Bob, Carol });

            counts[LinkState.Linked].Should().Be(1);
            counts[LinkState.Unlinked].Should().Be(2, "an empty token is not a link");
            counts[LinkState.Unconfigured].Should().Be(0);
        }

        [Fact]
        public void WithoutAUrl_EveryoneIsUnconfigured_AndTheGaugeSaysSo()
        {
            var metrics = new MetricsRegistry(CadenceMetrics.All);

            StorytellerLinkCensus.Record(metrics, new PluginConfiguration(), new[] { Alice, Bob });

            var text = metrics.Render();
            text.Should().Contain("cadence_storyteller_links{state=\"unconfigured\"} 2\n")
                .And.Contain("cadence_storyteller_links{state=\"unlinked\"} 0\n")
                .And.Contain("cadence_storyteller_links{state=\"linked\"} 0\n");
        }
    }
}
