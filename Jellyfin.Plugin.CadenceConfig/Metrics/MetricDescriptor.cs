using System;
using System.Collections.Generic;

namespace Jellyfin.Plugin.CadenceConfig.Metrics
{
    /// <summary>
    /// What a metric IS, declared once: its name, kind, help text, label names (positional at the call
    /// site) and, for a histogram, its bucket upper bounds. The registry refuses a sample that does not
    /// match its descriptor, so a wrong label count is a test failure, not a malformed scrape.
    /// </summary>
    /// <param name="Name">The full metric name (<c>cadence_…</c>, unit suffix, <c>_total</c> for counters).</param>
    /// <param name="Type">The kind.</param>
    /// <param name="Help">The <c># HELP</c> line.</param>
    /// <param name="LabelNames">The label names, in the order call sites pass values.</param>
    /// <param name="Buckets">Histogram upper bounds, ascending (null for counters and gauges).</param>
    public sealed record MetricDescriptor(
        string Name,
        MetricType Type,
        string Help,
        IReadOnlyList<string> LabelNames,
        IReadOnlyList<double>? Buckets = null)
    {
        /// <summary>A counter.</summary>
        /// <param name="name">The name (ends in <c>_total</c>).</param>
        /// <param name="help">The help text.</param>
        /// <param name="labels">The label names.</param>
        /// <returns>The descriptor.</returns>
        public static MetricDescriptor Counter(string name, string help, params string[] labels) =>
            new(name, MetricType.Counter, help, labels);

        /// <summary>A gauge.</summary>
        /// <param name="name">The name.</param>
        /// <param name="help">The help text.</param>
        /// <param name="labels">The label names.</param>
        /// <returns>The descriptor.</returns>
        public static MetricDescriptor Gauge(string name, string help, params string[] labels) =>
            new(name, MetricType.Gauge, help, labels);

        /// <summary>A histogram with fixed buckets.</summary>
        /// <param name="name">The name (ends in its unit, e.g. <c>_seconds</c>).</param>
        /// <param name="help">The help text.</param>
        /// <param name="buckets">The upper bounds, ascending.</param>
        /// <param name="labels">The label names.</param>
        /// <returns>The descriptor.</returns>
        public static MetricDescriptor Histogram(string name, string help, IReadOnlyList<double> buckets, params string[] labels)
        {
            ArgumentNullException.ThrowIfNull(buckets);
            if (buckets.Count == 0)
            {
                throw new ArgumentException("A histogram needs at least one bucket.", nameof(buckets));
            }

            return new(name, MetricType.Histogram, help, labels, buckets);
        }
    }
}
