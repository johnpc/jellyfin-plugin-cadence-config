using System;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Scores;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class ScoreRefreshPlanTests
    {
        private static readonly DateTimeOffset Now = new(2026, 12, 28, 12, 0, 0, TimeSpan.Zero);

        private static BookScore At(MatchState state, TimeSpan age) => new() { State = state, FetchedAt = Now - age, MatcherVersion = ScoreMatcher.Version };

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
        public void ShouldRefresh_AMissOrErrorFromAnOlderMatcher_AtOnce()
        {
            var stale = At(MatchState.Unmatched, TimeSpan.FromMinutes(1));
            stale.MatcherVersion = ScoreMatcher.Version - 1;
            ScoreRefreshPlan.ShouldRefresh(stale, Now).Should().BeTrue("the new rules may match it now");

            var unversioned = At(MatchState.Error, TimeSpan.FromMinutes(1));
            unversioned.MatcherVersion = 0;
            ScoreRefreshPlan.ShouldRefresh(unversioned, Now).Should().BeTrue("files written before versions existed count as oldest");

            var match = At(MatchState.Matched, TimeSpan.FromMinutes(1));
            match.MatcherVersion = ScoreMatcher.Version - 1;
            ScoreRefreshPlan.ShouldRefresh(match, Now).Should().BeFalse("a verified match is not re-read for a rule change");
        }

        [Fact]
        public void ShouldRefresh_WhenTheBooksTitleOrAuthorChanged_WhateverTheState()
        {
            var match = At(MatchState.Matched, TimeSpan.FromMinutes(1));
            match.Title = "Blade Runner";
            match.Author = "Philip K. Dick";
            ScoreRefreshPlan.ShouldRefresh(match, Now, "Blade Runner", "Philip K. Dick").Should().BeFalse("nothing changed");
            ScoreRefreshPlan.ShouldRefresh(match, Now, "Do Androids Dream of Electric Sheep?", "Philip K. Dick").Should().BeTrue("retitled — maybe a different work");
            var miss = At(MatchState.Unmatched, TimeSpan.FromMinutes(1));
            miss.Title = "A Whole Life";
            miss.Author = "Sam Peter Jackson";
            ScoreRefreshPlan.ShouldRefresh(miss, Now, "A Whole Life", "Robert Seethaler").Should().BeTrue("the author tag was fixed");
            ScoreRefreshPlan.ShouldRefresh(miss, Now, "A WHOLE LIFE (Unabridged)", "Sam Peter Jackson").Should().BeFalse("only spelling noise differs");
            ScoreRefreshPlan.ShouldRefresh(null, Now, "Anything", string.Empty).Should().BeTrue();
        }

        [Fact]
        public void ShouldRefresh_AnErrorAfterAnHour()
        {
            ScoreRefreshPlan.ShouldRefresh(At(MatchState.Error, TimeSpan.FromMinutes(59)), Now).Should().BeFalse();
            ScoreRefreshPlan.ShouldRefresh(At(MatchState.Error, TimeSpan.FromMinutes(60)), Now).Should().BeTrue();
        }
    }
}
