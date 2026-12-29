using System;

namespace Jellyfin.Plugin.CadenceConfig.Discover
{
    /// <summary>
    /// One process-wide value rebuilt at most once per <see cref="Ttl"/>: the library-wide indexes
    /// (every audio track, every artist and album) are heavy to enumerate, and Discover asks for them
    /// on every card. One builder runs at a time; concurrent callers wait for it rather than building
    /// their own copy.
    /// </summary>
    /// <typeparam name="T">The cached value.</typeparam>
    public sealed class SnapshotCache<T>
        where T : class
    {
        private readonly Func<T> _build;
        private readonly Func<DateTimeOffset> _now;
        private readonly object _gate = new();
        private T? _value;
        private DateTimeOffset _builtAt;

        /// <summary>Initializes a new instance of the <see cref="SnapshotCache{T}"/> class.</summary>
        /// <param name="build">Builds the value.</param>
        /// <param name="ttl">How long a built value is reused.</param>
        /// <param name="now">The clock.</param>
        public SnapshotCache(Func<T> build, TimeSpan ttl, Func<DateTimeOffset> now)
        {
            _build = build;
            Ttl = ttl;
            _now = now;
        }

        /// <summary>Gets how long a built value is reused.</summary>
        public TimeSpan Ttl { get; }

        /// <summary>The current value, rebuilt when the previous one is older than <see cref="Ttl"/>.</summary>
        /// <returns>The value.</returns>
        public T Get()
        {
            lock (_gate)
            {
                var now = _now();
                if (_value == null || now - _builtAt >= Ttl)
                {
                    _value = _build();
                    _builtAt = now;
                }

                return _value;
            }
        }
    }
}
