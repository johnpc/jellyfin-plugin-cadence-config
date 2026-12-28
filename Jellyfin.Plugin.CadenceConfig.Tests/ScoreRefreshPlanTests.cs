using System;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Scores;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class ScoreRefreshPlanTests
    {
        private static readonly DateTimeOffset Now = new(2026, 12, 28, 12, 0, 0, TimeSpan.Zero);

        private static BookScore At(MatchState state, TimeSpan age) => new() { State = state, FetchedAt = Now - age };

        [Fact]
        public void ShouldRefresh_ANeverSeenBook()
        {
            ScoreRefreshPlan.ShouldRefresh(null, Now).Should().BeTrue();
        }

        [Theory]
        [InlineData(MatchState.Matched, 6, false)]
        [InlineData(MatchState.Matched, 7, true)]
        [InlineData(MatchState.Unmatched, 0.5, false)]
        [InlineData(MatchState.Unmatched, 1, true)]
        public void ShouldRefresh_ByStateAndAgeInDays(MatchState state, double days, bool expected)
        {
            ScoreRefreshPlan.ShouldRefresh(At(state, TimeSpan.FromDays(days)), Now).Should().Be(expected);
        }

        [Fact]
        public void ShouldRefresh_AnErrorAfterAnHour()
        {
            ScoreRefreshPlan.ShouldRefresh(At(MatchState.Error, TimeSpan.FromMinutes(59)), Now).Should().BeFalse();
            ScoreRefreshPlan.ShouldRefresh(At(MatchState.Error, TimeSpan.FromMinutes(60)), Now).Should().BeTrue();
        }
    }
}
