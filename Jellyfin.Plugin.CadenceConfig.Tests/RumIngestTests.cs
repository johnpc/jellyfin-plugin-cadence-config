using System.Linq;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Metrics;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class RumIngestTests
    {
        private static RumEvent Ev(string? name, int count = 1) => new() { Name = name, Count = count };

        [Fact]
        public void TheAllowlist_IsExactlyTheContracts()
        {
            RumEventAllowlist.Names.Should().BeEquivalentTo(
                "app_launched", "play_started", "play_error", "search", "download_started", "download_completed",
                "request_music", "request_book", "offline_entered", "cast_started", "read_along_opened");
            RumEventAllowlist.IsAllowed("search").Should().BeTrue();
            RumEventAllowlist.IsAllowed("Search").Should().BeFalse("exact match only");
            RumEventAllowlist.IsAllowed("drop table").Should().BeFalse();
            RumEventAllowlist.IsAllowed(null).Should().BeFalse();
        }

        [Fact]
        public void Verdict_RefusesMoreThanFiftyEvents()
        {
            RumIngest.MaxEvents.Should().Be(50);
            RumIngest.Verdict(null).Should().Be(RumBatchVerdict.Accepted);
            RumIngest.Verdict(new RumRequest()).Should().Be(RumBatchVerdict.Accepted);
            RumIngest.Verdict(new RumRequest { Events = Enumerable.Repeat(Ev("search"), 50).ToList() }).Should().Be(RumBatchVerdict.Accepted);
            RumIngest.Verdict(new RumRequest { Events = Enumerable.Repeat(Ev("search"), 51).ToList() }).Should().Be(RumBatchVerdict.TooLarge);
        }

        [Fact]
        public void Tally_SumsAllowlistedNames_ClampsCounts_DropsTheRest()
        {
            var tally = RumIngest.Tally(new RumRequest
            {
                Events = new[] { Ev("search", 3), Ev("search", 0), Ev("play_started", -5), Ev("play_error", 5000), Ev("made_up", 9), Ev(null), null! },
            });

            tally.Should().Equal(new System.Collections.Generic.Dictionary<string, int>
            {
                ["search"] = 4,
                ["play_started"] = 1,
                ["play_error"] = RumIngest.MaxCountPerEvent,
            });
            RumIngest.Tally(null).Should().BeEmpty();
        }

        [Fact]
        public void Record_CountsIntoClientEvents_ByEventOnly()
        {
            var metrics = new MetricsRegistry(CadenceMetrics.All);

            RumIngest.Record(metrics, new RumRequest { Events = new[] { Ev("app_launched"), Ev("search", 2), Ev("evil\"label", 1) } });
            RumIngest.Record(metrics, new RumRequest { Events = new[] { Ev("search") } });

            var text = metrics.Render();
            text.Should().Contain("cadence_client_events_total{event=\"app_launched\"} 1\n")
                .And.Contain("cadence_client_events_total{event=\"search\"} 3\n")
                .And.NotContain("evil");
        }
    }
}
