using System;
using System.Collections.Generic;

namespace Jellyfin.Plugin.CadenceConfig.Metrics
{
    /// <summary>
    /// One labelled time series inside the registry: a counter/gauge value, or a histogram's cumulative
    /// bucket counts, sum and count. Mutated only under the registry's lock.
    /// </summary>
    public sealed class MetricSeries
    {
        /// <summary>Initializes a new instance of the <see cref="MetricSeries"/> class.</summary>
        /// <param name="labelValues">The label values, in descriptor order.</param>
        /// <param name="bucketCount">How many histogram buckets to keep (0 for counters and gauges).</param>
        public MetricSeries(IReadOnlyList<string> labelValues, int bucketCount)
        {
            LabelValues = labelValues;
            BucketCounts = new long[bucketCount];
        }

        /// <summary>Gets the label values, in descriptor order.</summary>
        public IReadOnlyList<string> LabelValues { get; }

        /// <summary>Gets the counter total or the gauge's current value.</summary>
        public double Value { get; private set; }

        /// <summary>Gets the histogram's sum of observations.</summary>
        public double Sum { get; private set; }

        /// <summary>Gets the histogram's number of observations.</summary>
        public long Count { get; private set; }

        /// <summary>Gets the cumulative count per bucket (observations ≤ that bucket's upper bound).</summary>
        public IReadOnlyList<long> BucketCounts { get; }

        /// <summary>Adds to the counter.</summary>
        /// <param name="by">The amount (≥ 0).</param>
        public void Add(double by)
        {
            if (by < 0 || double.IsNaN(by))
            {
                throw new ArgumentOutOfRangeException(nameof(by), by, "A counter only goes up.");
            }

            Value += by;
        }

        /// <summary>Sets the gauge.</summary>
        /// <param name="value">The value.</param>
        public void Set(double value) => Value = value;

        /// <summary>Records one histogram observation.</summary>
        /// <param name="value">The observation.</param>
        /// <param name="buckets">The upper bounds, ascending.</param>
        public void Observe(double value, IReadOnlyList<double> buckets)
        {
            var counts = (long[])BucketCounts;
            for (var i = 0; i < buckets.Count; i++)
            {
                if (value <= buckets[i])
                {
                    counts[i]++;
                }
            }

            Sum += value;
            Count++;
        }
    }
}
