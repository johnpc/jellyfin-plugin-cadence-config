using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Scores;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class ScoreThrottleTests
    {
        private DateTimeOffset _now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        private readonly List<TimeSpan> _waits = new();

        private ScoreThrottle Throttle() => new(TimeSpan.FromSeconds(1), () => _now, (span, _) =>
        {
            _waits.Add(span);
            _now += span;
            return Task.CompletedTask;
        });

        [Fact]
        public async Task WaitAsync_LetsTheFirstRequestGoAndSpacesTheNext()
        {
            var throttle = Throttle();

            await throttle.WaitAsync(CancellationToken.None);
            await throttle.WaitAsync(CancellationToken.None);
            _now += TimeSpan.FromSeconds(5);
            await throttle.WaitAsync(CancellationToken.None);

            _waits.Should().Equal(TimeSpan.FromSeconds(1));
        }

        [Fact]
        public async Task Penalize_PushesTheNextRequestOut()
        {
            var throttle = Throttle();
            await throttle.WaitAsync(CancellationToken.None);

            throttle.Penalize(TimeSpan.FromSeconds(30));
            await throttle.WaitAsync(CancellationToken.None);

            _waits.Should().Equal(TimeSpan.FromSeconds(30));
        }

        [Fact]
        public void BackoffFor_UsesRetryAfterOrAMinute()
        {
            ScoreThrottle.BackoffFor(TimeSpan.FromSeconds(7)).Should().Be(TimeSpan.FromSeconds(7));
            ScoreThrottle.BackoffFor(null).Should().Be(TimeSpan.FromSeconds(60));
            ScoreThrottle.BackoffFor(TimeSpan.Zero).Should().Be(TimeSpan.FromSeconds(60));
        }

        [Fact]
        public async Task RealTime_Constructs()
        {
            await ScoreThrottle.RealTime(TimeSpan.Zero).WaitAsync(CancellationToken.None);
        }
    }
}
