using System;
using System.Collections.Generic;

namespace Jellyfin.Plugin.CadenceConfig.Metrics
{
    /// <summary>
    /// The only client event names that become a label value. Anything else a client sends is dropped —
    /// never stored, never a label — so a misbehaving client cannot grow the series set.
    /// </summary>
    public static class RumEventAllowlist
    {
        private static readonly HashSet<string> Allowed = new(StringComparer.Ordinal)
        {
            "app_launched",
            "play_started",
            "play_error",
            "search",
            "download_started",
            "download_completed",
            "request_music",
            "request_book",
            "offline_entered",
            "cast_started",
            "read_along_opened",
        };

        /// <summary>Gets the allowlisted names.</summary>
        public static IReadOnlyCollection<string> Names => Allowed;

        /// <summary>Whether a name may be counted (exact, case-sensitive match).</summary>
        /// <param name="name">The client's event name.</param>
        /// <returns>True when allowlisted.</returns>
        public static bool IsAllowed(string? name) => name != null && Allowed.Contains(name);
    }
}
