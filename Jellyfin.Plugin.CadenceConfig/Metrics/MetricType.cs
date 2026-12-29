namespace Jellyfin.Plugin.CadenceConfig.Metrics
{
    /// <summary>The Prometheus metric kinds this plugin emits (text exposition 0.0.4 vocabulary).</summary>
    public enum MetricType
    {
        /// <summary>Monotonically increasing total; rendered as <c>counter</c>.</summary>
        Counter,

        /// <summary>A value set to whatever is current; rendered as <c>gauge</c>.</summary>
        Gauge,

        /// <summary>Observations bucketed by fixed upper bounds, plus <c>_sum</c> and <c>_count</c>; rendered as <c>histogram</c>.</summary>
        Histogram,
    }
}
