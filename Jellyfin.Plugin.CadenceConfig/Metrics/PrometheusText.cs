using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Jellyfin.Plugin.CadenceConfig.Metrics
{
    /// <summary>
    /// The spelling rules of Prometheus text exposition 0.0.4: number formatting, label-value escaping
    /// and the <c>{a="x",b="y"}</c> label block. Pure string functions; the registry assembles lines from them.
    /// </summary>
    public static class PrometheusText
    {
        /// <summary>The content type a scraper expects for this format.</summary>
        public const string ContentType = "text/plain; version=0.0.4; charset=utf-8";

        /// <summary>Formats a sample value: shortest round-trip decimal, <c>+Inf</c>/<c>-Inf</c>/<c>NaN</c> as Prometheus spells them.</summary>
        /// <param name="value">The value.</param>
        /// <returns>The text.</returns>
        public static string FormatValue(double value)
        {
            if (double.IsPositiveInfinity(value))
            {
                return "+Inf";
            }

            if (double.IsNegativeInfinity(value))
            {
                return "-Inf";
            }

            return double.IsNaN(value) ? "NaN" : value.ToString("R", CultureInfo.InvariantCulture);
        }

        /// <summary>Escapes a label value: backslash, double quote and newline.</summary>
        /// <param name="value">The raw value.</param>
        /// <returns>The escaped value (without quotes).</returns>
        public static string EscapeLabelValue(string value)
        {
            return value
                .Replace("\\", "\\\\", System.StringComparison.Ordinal)
                .Replace("\"", "\\\"", System.StringComparison.Ordinal)
                .Replace("\n", "\\n", System.StringComparison.Ordinal);
        }

        /// <summary>Escapes a help line: backslash and newline.</summary>
        /// <param name="help">The raw help text.</param>
        /// <returns>The escaped text.</returns>
        public static string EscapeHelp(string help)
        {
            return help
                .Replace("\\", "\\\\", System.StringComparison.Ordinal)
                .Replace("\n", "\\n", System.StringComparison.Ordinal);
        }

        /// <summary>
        /// The label block for a sample: <c>{name="value",…}</c>, with an optional trailing label (a
        /// histogram's <c>le</c>), or empty when there are no labels at all.
        /// </summary>
        /// <param name="names">The label names.</param>
        /// <param name="values">The label values, same order.</param>
        /// <param name="extraName">An extra label name, or null.</param>
        /// <param name="extraValue">The extra label's value.</param>
        /// <returns>The block.</returns>
        public static string Labels(IReadOnlyList<string> names, IReadOnlyList<string> values, string? extraName = null, string? extraValue = null)
        {
            if (names.Count == 0 && extraName == null)
            {
                return string.Empty;
            }

            var sb = new StringBuilder("{");
            for (var i = 0; i < names.Count; i++)
            {
                if (i > 0)
                {
                    sb.Append(',');
                }

                sb.Append(names[i]).Append("=\"").Append(EscapeLabelValue(values[i])).Append('"');
            }

            if (extraName != null)
            {
                if (names.Count > 0)
                {
                    sb.Append(',');
                }

                sb.Append(extraName).Append("=\"").Append(EscapeLabelValue(extraValue ?? string.Empty)).Append('"');
            }

            return sb.Append('}').ToString();
        }

        /// <summary>The <c>TYPE</c> keyword for a kind.</summary>
        /// <param name="type">The kind.</param>
        /// <returns><c>counter</c>, <c>gauge</c> or <c>histogram</c>.</returns>
        public static string TypeName(MetricType type) => type switch
        {
            MetricType.Counter => "counter",
            MetricType.Gauge => "gauge",
            _ => "histogram",
        };
    }
}
