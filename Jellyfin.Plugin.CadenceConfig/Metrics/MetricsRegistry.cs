using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Jellyfin.Plugin.CadenceConfig.Metrics
{
    /// <summary>
    /// The in-process store behind <c>GET /Cadence/Metrics</c>: a hand-rolled, thread-safe Prometheus
    /// registry (no NuGet — Jellyfin already loads prometheus-net and a second copy would clash). Every
    /// metric must be declared up front; a sample that names an unknown metric, the wrong kind or the
    /// wrong number of labels throws, so instrumentation mistakes surface in tests instead of as a
    /// malformed scrape. Rendering is text exposition 0.0.4 with <c># HELP</c>/<c># TYPE</c> per metric,
    /// histogram <c>_bucket{le=…}</c> rows ending in <c>+Inf</c>, then <c>_sum</c> and <c>_count</c>.
    /// </summary>
    public sealed class MetricsRegistry : IMetrics
    {
        private readonly object _gate = new();
        private readonly IReadOnlyList<MetricDescriptor> _descriptors;
        private readonly Dictionary<string, MetricDescriptor> _byName = new(StringComparer.Ordinal);
        private readonly Dictionary<string, SortedDictionary<string, MetricSeries>> _series = new(StringComparer.Ordinal);

        /// <summary>Initializes a new instance of the <see cref="MetricsRegistry"/> class.</summary>
        /// <param name="descriptors">Every metric that may be recorded, in exposition order.</param>
        public MetricsRegistry(IEnumerable<MetricDescriptor> descriptors)
        {
            _descriptors = descriptors.ToList();
            foreach (var descriptor in _descriptors)
            {
                _byName.Add(descriptor.Name, descriptor);
                _series.Add(descriptor.Name, new SortedDictionary<string, MetricSeries>(StringComparer.Ordinal));
            }
        }

        /// <inheritdoc />
        public bool Enabled => true;

        /// <inheritdoc />
        public void Increment(string name, params string[] labelValues) => Add(name, 1, labelValues);

        /// <inheritdoc />
        public void Add(string name, double by, params string[] labelValues) =>
            Mutate(name, MetricType.Counter, labelValues, (series, _) => series.Add(by));

        /// <inheritdoc />
        public void SetGauge(string name, double value, params string[] labelValues) =>
            Mutate(name, MetricType.Gauge, labelValues, (series, _) => series.Set(value));

        /// <inheritdoc />
        public void Observe(string name, double value, params string[] labelValues) =>
            Mutate(name, MetricType.Histogram, labelValues, (series, descriptor) => series.Observe(value, descriptor.Buckets!));

        /// <inheritdoc />
        public string Render()
        {
            var sb = new StringBuilder();
            lock (_gate)
            {
                foreach (var descriptor in _descriptors)
                {
                    sb.Append("# HELP ").Append(descriptor.Name).Append(' ').Append(PrometheusText.EscapeHelp(descriptor.Help)).Append('\n');
                    sb.Append("# TYPE ").Append(descriptor.Name).Append(' ').Append(PrometheusText.TypeName(descriptor.Type)).Append('\n');
                    foreach (var series in _series[descriptor.Name].Values)
                    {
                        if (descriptor.Type == MetricType.Histogram)
                        {
                            RenderHistogram(sb, descriptor, series);
                        }
                        else
                        {
                            sb.Append(descriptor.Name).Append(PrometheusText.Labels(descriptor.LabelNames, series.LabelValues)).Append(' ').Append(PrometheusText.FormatValue(series.Value)).Append('\n');
                        }
                    }
                }
            }

            return sb.ToString();
        }

        private static void RenderHistogram(StringBuilder sb, MetricDescriptor descriptor, MetricSeries series)
        {
            var buckets = descriptor.Buckets!;
            for (var i = 0; i < buckets.Count; i++)
            {
                sb.Append(descriptor.Name).Append("_bucket")
                    .Append(PrometheusText.Labels(descriptor.LabelNames, series.LabelValues, "le", PrometheusText.FormatValue(buckets[i])))
                    .Append(' ').Append(series.BucketCounts[i].ToString(System.Globalization.CultureInfo.InvariantCulture)).Append('\n');
            }

            sb.Append(descriptor.Name).Append("_bucket")
                .Append(PrometheusText.Labels(descriptor.LabelNames, series.LabelValues, "le", "+Inf"))
                .Append(' ').Append(series.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append('\n');
            sb.Append(descriptor.Name).Append("_sum").Append(PrometheusText.Labels(descriptor.LabelNames, series.LabelValues)).Append(' ').Append(PrometheusText.FormatValue(series.Sum)).Append('\n');
            sb.Append(descriptor.Name).Append("_count").Append(PrometheusText.Labels(descriptor.LabelNames, series.LabelValues)).Append(' ').Append(series.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append('\n');
        }

        private void Mutate(string name, MetricType expected, string[] labelValues, Action<MetricSeries, MetricDescriptor> change)
        {
            ArgumentNullException.ThrowIfNull(labelValues);
            if (!_byName.TryGetValue(name, out var descriptor))
            {
                throw new ArgumentException($"Unknown metric '{name}'.", nameof(name));
            }

            if (descriptor.Type != expected)
            {
                throw new InvalidOperationException($"'{name}' is a {descriptor.Type}, not a {expected}.");
            }

            if (labelValues.Length != descriptor.LabelNames.Count)
            {
                throw new ArgumentException($"'{name}' takes {descriptor.LabelNames.Count} label(s), got {labelValues.Length}.", nameof(labelValues));
            }

            var key = string.Join('\u0001', labelValues);
            lock (_gate)
            {
                var all = _series[name];
                if (!all.TryGetValue(key, out var series))
                {
                    series = new MetricSeries(labelValues, descriptor.Buckets?.Count ?? 0);
                    all.Add(key, series);
                }

                change(series, descriptor);
            }
        }
    }
}
