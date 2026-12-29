using System;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>
    /// Remembers that Hardcover answered 429 and holds every further call for a while, so a cold
    /// "New from authors" scan (dozens of requests) stops at the first refusal instead of burning
    /// the whole limit and so the next requests skip the network entirely. Clock-injected, pure.
    /// </summary>
    public sealed class RateLimitPause
    {
        /// <summary>How long Hardcover is left alone after a 429.</summary>
        public static readonly TimeSpan Hold = TimeSpan.FromSeconds(90);

        private readonly object _gate = new();
        private DateTimeOffset? _until;

        /// <summary>Whether Hardcover should not be asked right now.</summary>
        /// <param name="now">The clock.</param>
        /// <returns>True while a hold is active.</returns>
        public bool IsPaused(DateTimeOffset now)
        {
            lock (_gate)
            {
                return _until is { } u && now < u;
            }
        }

        /// <summary>Starts (or extends) the hold after a 429.</summary>
        /// <param name="now">The clock.</param>
        public void NoteRefused(DateTimeOffset now)
        {
            lock (_gate)
            {
                _until = now + Hold;
            }
        }
    }
}
