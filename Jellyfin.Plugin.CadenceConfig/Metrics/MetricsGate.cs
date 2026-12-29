using System;
using System.Diagnostics.CodeAnalysis;

namespace Jellyfin.Plugin.CadenceConfig.Metrics
{
    /// <summary>
    /// The switch: metrics exist only when the Jellyfin process has <c>CADENCE_METRICS_ENABLED=true</c>
    /// in its environment. Read once at startup; other self-hosters never pay for collection.
    /// </summary>
    public static class MetricsGate
    {
        /// <summary>The environment variable.</summary>
        public const string Variable = "CADENCE_METRICS_ENABLED";

        /// <summary>Whether a raw variable value turns metrics on: <c>true</c>, <c>1</c>, <c>yes</c> or <c>on</c>, any case, trimmed.</summary>
        /// <param name="raw">The variable's value, or null when unset.</param>
        /// <returns>True to collect and expose metrics.</returns>
        public static bool IsEnabled(string? raw)
        {
            var value = raw?.Trim();
            return string.Equals(value, "true", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "1", StringComparison.Ordinal)
                || string.Equals(value, "yes", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "on", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Reads the gate from the process environment.</summary>
        /// <returns>True to collect and expose metrics.</returns>
        [ExcludeFromCodeCoverage]
        public static bool FromEnvironment() => IsEnabled(Environment.GetEnvironmentVariable(Variable));
    }
}
