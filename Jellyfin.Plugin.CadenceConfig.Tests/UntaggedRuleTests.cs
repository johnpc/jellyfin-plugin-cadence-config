using System;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Sync;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class UntaggedRuleTests
    {
        private static readonly DateTime Now = new(2026, 12, 6, 22, 0, 0, DateTimeKind.Utc);

        [Fact]
        public void IsUntagged_FlagsARecentTrackWithNoArtistOfAnyKind()
        {
            UntaggedRule.IsUntagged(0, 0, Now.AddHours(-1), Now).Should().BeTrue();
        }

        [Fact]
        public void IsUntagged_IgnoresTracksWithAnyArtist()
        {
            UntaggedRule.IsUntagged(1, 0, Now.AddHours(-1), Now).Should().BeFalse();
            UntaggedRule.IsUntagged(0, 1, Now.AddHours(-1), Now).Should().BeFalse();
        }

        [Fact]
        public void IsUntagged_IgnoresOldTracks_AndClockSkewIntoTheFuture()
        {
            // A long-standing artist-less file is somebody's deliberate oddity, not a half-indexed download.
            UntaggedRule.IsUntagged(0, 0, Now.AddDays(-8), Now).Should().BeFalse();
            UntaggedRule.IsUntagged(0, 0, Now.AddMinutes(5), Now).Should().BeFalse();
        }
    }
}
