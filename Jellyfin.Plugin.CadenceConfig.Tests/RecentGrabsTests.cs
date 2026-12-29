using System;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.BooksDiscover;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class RecentGrabsTests
    {
        [Fact]
        public void Remembers_ForTwentyFourHours()
        {
            var clock = DateTimeOffset.Parse("2026-12-29T12:00:00Z", System.Globalization.CultureInfo.InvariantCulture);
            var grabs = new RecentGrabs(() => clock);

            grabs.Contains("Project Hail Mary", "Andy Weir").Should().BeFalse();
            grabs.Record("Project Hail Mary", "Andy Weir");
            grabs.Contains("Project Hail Mary", "Andy Weir").Should().BeTrue();

            clock = clock.AddHours(23).AddMinutes(59);
            grabs.Contains("Project Hail Mary", "Andy Weir").Should().BeTrue();
            clock = clock.AddMinutes(1);
            grabs.Contains("Project Hail Mary", "Andy Weir").Should().BeFalse();
            RecentGrabs.Ttl.Should().Be(TimeSpan.FromHours(24));
        }

        [Fact]
        public void Matches_TheSameBookWrittenDifferently()
        {
            var grabs = new RecentGrabs(() => DateTimeOffset.UnixEpoch);
            grabs.Record("Project Hail Mary (Unabridged)", "Weir, Andy");

            grabs.Contains("project hail mary", "Andy Weir").Should().BeTrue();
            grabs.Contains("Project Hail Mary", null).Should().BeFalse("a grab for a named author is not a grab for an unknown one");
            grabs.Contains("Project Hail Mary", "Frank Herbert").Should().BeFalse();
            grabs.Contains("The Martian", "Andy Weir").Should().BeFalse();
        }

        [Fact]
        public void BlankTitles_AreNeverRemembered_AndStaleEntriesArePruned()
        {
            var clock = DateTimeOffset.UnixEpoch;
            var grabs = new RecentGrabs(() => clock);

            grabs.Record(" ", "Someone");
            grabs.Contains(" ", "Someone").Should().BeFalse();
            RecentGrabs.KeyOf(null, "x").Should().BeEmpty();
            RecentGrabs.KeyOf("Dune", null).Should().Be("dune|");
            RecentGrabs.KeyOf("Dune", "Frank Herbert").Should().Be("dune|frank herbert");

            grabs.Record("Old", "A");
            clock = clock.AddDays(2);
            grabs.Record("New", "B");
            grabs.Contains("Old", "A").Should().BeFalse();
            grabs.Contains("New", "B").Should().BeTrue();
        }
    }
}
