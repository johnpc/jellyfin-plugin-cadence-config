using System;
using System.Threading;
using System.Threading.Tasks;

namespace Jellyfin.Plugin.CadenceConfig.Scores
{
    /// <summary>
    /// Spaces requests to one provider: at most one per <c>minInterval</c>, and a pause when the provider
    /// answers 429. Clock and delay are injected so the rule is unit-tested without sleeping.
    /// </summary>
    public sealed class ScoreThrottle
    {
        private readonly TimeSpan _minInterval;
        private readonly Func<DateTimeOffset> _clock;
        private readonly Func<TimeSpan, CancellationToken, Task> _delay;
        private DateTimeOffset _notBefore = DateTimeOffset.MinValue;

        /// <summary>Initializes a new instance of the <see cref="ScoreThrottle"/> class.</summary>
        /// <param name="minInterval">The minimum gap between two requests.</param>
        /// <param name="clock">Supplies the current time.</param>
        /// <param name="delay">Waits for a span (Task.Delay in production).</param>
        public ScoreThrottle(TimeSpan minInterval, Func<DateTimeOffset> clock, Func<TimeSpan, CancellationToken, Task> delay)
        {
            _minInterval = minInterval;
            _clock = clock;
            _delay = delay;
        }

        /// <summary>A throttle for real time.</summary>
        /// <param name="minInterval">The minimum gap between two requests.</param>
        /// <returns>The throttle.</returns>
        public static ScoreThrottle RealTime(TimeSpan minInterval) =>
            new(minInterval, () => DateTimeOffset.UtcNow, Task.Delay);

        /// <summary>The pause a 429 calls for: the provider's Retry-After when given, else a full minute.</summary>
        /// <param name="retryAfter">The provider's Retry-After, or null.</param>
        /// <returns>The pause.</returns>
        public static TimeSpan BackoffFor(TimeSpan? retryAfter) =>
            retryAfter is { } r && r > TimeSpan.Zero ? r : TimeSpan.FromSeconds(60);

        /// <summary>Waits until the next request is allowed, then reserves the following slot.</summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>A task that completes when a request may go out.</returns>
        public async Task WaitAsync(CancellationToken cancellationToken)
        {
            var now = _clock();
            if (_notBefore > now)
            {
                await _delay(_notBefore - now, cancellationToken).ConfigureAwait(false);
                now = _notBefore;
            }

            _notBefore = now + _minInterval;
        }

        /// <summary>Pushes the next allowed request out by a backoff (after a 429).</summary>
        /// <param name="backoff">The pause.</param>
        public void Penalize(TimeSpan backoff)
        {
            var until = _clock() + backoff;
            if (until > _notBefore)
            {
                _notBefore = until;
            }
        }
    }
}
