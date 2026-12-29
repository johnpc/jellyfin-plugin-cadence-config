using System;
using System.Collections.Generic;
using Jellyfin.Plugin.CadenceConfig.Configuration;
using Jellyfin.Plugin.CadenceConfig.Storyteller;

namespace Jellyfin.Plugin.CadenceConfig.Metrics
{
    /// <summary>Counts Jellyfin users by <see cref="LinkState"/> for <c>cadence_storyteller_links</c>. Every state is reported, zero included. Pure.</summary>
    public static class StorytellerLinkCensus
    {
        /// <summary>Counts users per state.</summary>
        /// <param name="config">The plugin configuration (URL + links).</param>
        /// <param name="userIds">Every Jellyfin user.</param>
        /// <returns>State → number of users.</returns>
        public static IReadOnlyDictionary<LinkState, int> Count(PluginConfiguration config, IEnumerable<Guid> userIds)
        {
            ArgumentNullException.ThrowIfNull(userIds);
            var counts = new Dictionary<LinkState, int>();
            foreach (LinkState state in Enum.GetValues<LinkState>())
            {
                counts[state] = 0;
            }

            foreach (var id in userIds)
            {
                counts[LinkStore.StateFor(config, id)]++;
            }

            return counts;
        }

        /// <summary>Sets the gauge for every state.</summary>
        /// <param name="metrics">Where to record.</param>
        /// <param name="config">The plugin configuration.</param>
        /// <param name="userIds">Every Jellyfin user.</param>
        public static void Record(IMetrics metrics, PluginConfiguration config, IEnumerable<Guid> userIds)
        {
            ArgumentNullException.ThrowIfNull(metrics);
            foreach (var (state, count) in Count(config, userIds))
            {
                metrics.SetGauge(CadenceMetrics.StorytellerLinks, count, MetricLabels.Lower(state));
            }
        }
    }
}
