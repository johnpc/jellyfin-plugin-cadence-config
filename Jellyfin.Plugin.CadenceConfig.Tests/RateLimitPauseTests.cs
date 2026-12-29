using System;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.BooksDiscover;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class RateLimitPauseTests
    {
        [Fact]
        public void HoldsForNinetySeconds_ThenLetsGo()
        {
            var t0 = new DateTimeOffset(2026, 12, 29, 21, 0, 0, TimeSpan.Zero);
            var pause = new RateLimitPause();

            pause.IsPaused(t0).Should().BeFalse();
            pause.NoteRefused(t0);
            pause.IsPaused(t0).Should().BeTrue();
            pause.IsPaused(t0.AddSeconds(89)).Should().BeTrue();
            pause.IsPaused(t0.AddSeconds(90)).Should().BeFalse();
        }
    }
}
