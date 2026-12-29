using System;
using System.Collections.Concurrent;

namespace Jellyfin.Plugin.CadenceConfig.Discover
{
    /// <summary>
    /// A per-caller answer reused for <see cref="Ttl"/>. New releases cost up to two Deezer calls per
    /// favorite artist, so a caller's answer is kept for hours rather than rebuilt per tab open.
    /// </summary>
    /// <typeparam name="T">The cached answer.</typeparam>
    public sealed class CallerCache<T>
        where T : class
    {
        private readonly Func<DateTimeOffset> _now;
        private readonly ConcurrentDictionary<Guid, (DateTimeOffset At, T Value)> _entries = new();

        /// <summary>Initializes a new instance of the <see cref="CallerCache{T}"/> class.</summary>
        /// <param name="ttl">How long a caller's answer is reused.</param>
        /// <param name="now">The clock.</param>
        public CallerCache(TimeSpan ttl, Func<DateTimeOffset> now)
        {
            Ttl = ttl;
            _now = now;
        }

        /// <summary>Gets how long a caller's answer is reused.</summary>
        public TimeSpan Ttl { get; }

        /// <summary>The caller's answer when it is younger than <see cref="Ttl"/>, else null.</summary>
        /// <param name="caller">The caller.</param>
        /// <returns>The cached answer, or null.</returns>
        public T? Fresh(Guid caller) =>
            _entries.TryGetValue(caller, out var e) && _now() - e.At < Ttl ? e.Value : null;

        /// <summary>Stores the caller's answer.</summary>
        /// <param name="caller">The caller.</param>
        /// <param name="value">The answer.</param>
        public void Put(Guid caller, T value) => _entries[caller] = (_now(), value);
    }
}
