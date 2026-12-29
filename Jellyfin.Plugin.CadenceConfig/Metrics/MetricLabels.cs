using System;
using System.Text;

namespace Jellyfin.Plugin.CadenceConfig.Metrics
{
    /// <summary>How an enum member becomes a label value. Pure.</summary>
    public static class MetricLabels
    {
        /// <summary>The member name lowercased with no separators: <c>OpenLibrary</c> → <c>openlibrary</c>.</summary>
        /// <param name="value">The member.</param>
        /// <returns>The label value.</returns>
        public static string Lower(Enum value)
        {
            ArgumentNullException.ThrowIfNull(value);
            return value.ToString().ToLowerInvariant();
        }

        /// <summary>The member name in snake_case: <c>ClientError</c> → <c>client_error</c>.</summary>
        /// <param name="value">The member.</param>
        /// <returns>The label value.</returns>
        public static string Snake(Enum value)
        {
            ArgumentNullException.ThrowIfNull(value);
            var name = value.ToString();
            var sb = new StringBuilder(name.Length + 4);
            for (var i = 0; i < name.Length; i++)
            {
                if (i > 0 && char.IsUpper(name[i]))
                {
                    sb.Append('_');
                }

                sb.Append(char.ToLowerInvariant(name[i]));
            }

            return sb.ToString();
        }
    }
}
