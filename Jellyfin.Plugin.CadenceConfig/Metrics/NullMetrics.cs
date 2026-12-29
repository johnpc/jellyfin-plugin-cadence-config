namespace Jellyfin.Plugin.CadenceConfig.Metrics
{
    /// <summary>The <see cref="IMetrics"/> used when the gate is off: records nothing, renders nothing.</summary>
    public sealed class NullMetrics : IMetrics
    {
        /// <summary>The one instance.</summary>
        public static readonly NullMetrics Instance = new();

        /// <inheritdoc />
        public bool Enabled => false;

        /// <inheritdoc />
        public void Increment(string name, params string[] labelValues)
        {
        }

        /// <inheritdoc />
        public void Add(string name, double by, params string[] labelValues)
        {
        }

        /// <inheritdoc />
        public void SetGauge(string name, double value, params string[] labelValues)
        {
        }

        /// <inheritdoc />
        public void Observe(string name, double value, params string[] labelValues)
        {
        }

        /// <inheritdoc />
        public string Render() => string.Empty;
    }
}
