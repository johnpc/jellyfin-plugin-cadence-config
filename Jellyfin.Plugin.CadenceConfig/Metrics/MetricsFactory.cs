using System;

namespace Jellyfin.Plugin.CadenceConfig.Metrics
{
    /// <summary>Builds the one <see cref="IMetrics"/> the plugin registers: a live registry with <c>cadence_build_info</c> already set, or the no-op.</summary>
    public static class MetricsFactory
    {
        /// <summary>The version label when the assembly has none.</summary>
        public const string UnknownVersion = "unknown";

        /// <summary>Creates the metrics sink.</summary>
        /// <param name="enabled">The gate (<see cref="MetricsGate"/>).</param>
        /// <param name="version">The plugin assembly version, or null.</param>
        /// <returns>A registry when enabled; <see cref="NullMetrics.Instance"/> otherwise.</returns>
        public static IMetrics Create(bool enabled, Version? version)
        {
            if (!enabled)
            {
                return NullMetrics.Instance;
            }

            var registry = new MetricsRegistry(CadenceMetrics.All);
            registry.SetGauge(CadenceMetrics.BuildInfo, 1, version?.ToString() ?? UnknownVersion);
            return registry;
        }
    }
}
