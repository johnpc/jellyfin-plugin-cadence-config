namespace Jellyfin.Plugin.CadenceConfig.Metrics
{
    /// <summary>
    /// Where the plugin records what happened. Label values are positional and must match the metric's
    /// <see cref="MetricDescriptor.LabelNames"/>. The production implementation is a
    /// <see cref="MetricsRegistry"/> when <c>CADENCE_METRICS_ENABLED</c> is on and <see cref="NullMetrics"/>
    /// otherwise, so call sites never check the gate.
    /// </summary>
    public interface IMetrics
    {
        /// <summary>Gets a value indicating whether anything is being collected (false for <see cref="NullMetrics"/>).</summary>
        bool Enabled { get; }

        /// <summary>Adds one to a counter.</summary>
        /// <param name="name">The counter's name.</param>
        /// <param name="labelValues">The label values, in descriptor order.</param>
        void Increment(string name, params string[] labelValues);

        /// <summary>Adds a non-negative amount to a counter.</summary>
        /// <param name="name">The counter's name.</param>
        /// <param name="by">How much to add (≥ 0).</param>
        /// <param name="labelValues">The label values, in descriptor order.</param>
        void Add(string name, double by, params string[] labelValues);

        /// <summary>Sets a gauge.</summary>
        /// <param name="name">The gauge's name.</param>
        /// <param name="value">The current value.</param>
        /// <param name="labelValues">The label values, in descriptor order.</param>
        void SetGauge(string name, double value, params string[] labelValues);

        /// <summary>Records one observation in a histogram.</summary>
        /// <param name="name">The histogram's name.</param>
        /// <param name="value">The observed value (seconds for duration histograms).</param>
        /// <param name="labelValues">The label values, in descriptor order.</param>
        void Observe(string name, double value, params string[] labelValues);

        /// <summary>Renders everything collected as Prometheus text exposition 0.0.4 (empty when disabled).</summary>
        /// <returns>The exposition text.</returns>
        string Render();
    }
}
