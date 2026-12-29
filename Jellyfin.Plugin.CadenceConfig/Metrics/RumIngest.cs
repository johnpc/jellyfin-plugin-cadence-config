using System;
using System.Collections.Generic;

namespace Jellyfin.Plugin.CadenceConfig.Metrics
{
    /// <summary>The rules of <c>POST /Cadence/Rum</c>: batch size, allowlist, per-event clamp. Pure; the controller only executes them.</summary>
    public static class RumIngest
    {
        /// <summary>The most events one batch may carry.</summary>
        public const int MaxEvents = 50;

        /// <summary>The most one event may claim in one batch (a client flushes every minute; more is a bug).</summary>
        public const int MaxCountPerEvent = 1000;

        /// <summary>Whether a batch is within limits.</summary>
        /// <param name="request">The body, or null.</param>
        /// <returns>The verdict.</returns>
        public static RumBatchVerdict Verdict(RumRequest? request) =>
            (request?.Events?.Count ?? 0) > MaxEvents ? RumBatchVerdict.TooLarge : RumBatchVerdict.Accepted;

        /// <summary>Sums the allowlisted events of a batch by name, each count clamped to 1…<see cref="MaxCountPerEvent"/>.</summary>
        /// <param name="request">The body, or null.</param>
        /// <returns>Name → total, allowlisted names only.</returns>
        public static IReadOnlyDictionary<string, int> Tally(RumRequest? request)
        {
            var tally = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var e in request?.Events ?? Array.Empty<RumEvent>())
            {
                if (e == null || !RumEventAllowlist.IsAllowed(e.Name))
                {
                    continue;
                }

                var count = Math.Clamp(e.Count, 1, MaxCountPerEvent);
                tally[e.Name!] = tally.TryGetValue(e.Name!, out var sum) ? sum + count : count;
            }

            return tally;
        }

        /// <summary>Counts an accepted batch into <c>cadence_client_events_total</c>.</summary>
        /// <param name="metrics">Where to record.</param>
        /// <param name="request">The body, or null.</param>
        public static void Record(IMetrics metrics, RumRequest? request)
        {
            ArgumentNullException.ThrowIfNull(metrics);
            foreach (var (name, count) in Tally(request))
            {
                metrics.Add(CadenceMetrics.ClientEvents, count, name);
            }
        }
    }
}
