using System;
using System.Collections.Generic;
using Jellyfin.Plugin.CadenceConfig.Sync;

namespace Jellyfin.Plugin.CadenceConfig.Metrics
{
    /// <summary>Counts a sync run's subscriptions by <see cref="SubscriptionFate"/> for <c>cadence_deezer_subscriptions</c>. Every fate is reported, zero included. Pure.</summary>
    public static class DeezerSubscriptionCensus
    {
        /// <summary>Counts fates.</summary>
        /// <param name="fates">One fate per subscription triaged this run.</param>
        /// <returns>Fate → count.</returns>
        public static IReadOnlyDictionary<SubscriptionFate, int> Count(IEnumerable<SubscriptionFate> fates)
        {
            ArgumentNullException.ThrowIfNull(fates);
            var counts = new Dictionary<SubscriptionFate, int>();
            foreach (SubscriptionFate fate in Enum.GetValues<SubscriptionFate>())
            {
                counts[fate] = 0;
            }

            foreach (var fate in fates)
            {
                counts[fate]++;
            }

            return counts;
        }

        /// <summary>Sets the gauge for every fate (<c>sync</c>, <c>owner_gone</c>, <c>playlist_gone</c>).</summary>
        /// <param name="metrics">Where to record.</param>
        /// <param name="fates">One fate per subscription triaged this run.</param>
        public static void Record(IMetrics metrics, IEnumerable<SubscriptionFate> fates)
        {
            ArgumentNullException.ThrowIfNull(metrics);
            foreach (var (fate, count) in Count(fates))
            {
                metrics.SetGauge(CadenceMetrics.DeezerSubscriptions, count, MetricLabels.Snake(fate));
            }
        }
    }
}
