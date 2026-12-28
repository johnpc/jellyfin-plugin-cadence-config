using System.Collections.Generic;
using System.Text.Json;

namespace Jellyfin.Plugin.CadenceConfig.Scores
{
    /// <summary>Tolerant readers over a provider's JSON: a missing or differently typed field reads as absent, never throws.</summary>
    public static class JsonFields
    {
        /// <summary>A string field, or empty.</summary>
        /// <param name="e">The object.</param>
        /// <param name="name">The field.</param>
        /// <returns>The value or empty.</returns>
        public static string Str(JsonElement e, string name) =>
            e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? string.Empty : string.Empty;

        /// <summary>A number field, or null.</summary>
        /// <param name="e">The object.</param>
        /// <param name="name">The field.</param>
        /// <returns>The value or null.</returns>
        public static double? Num(JsonElement e, string name) =>
            e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : null;

        /// <summary>The non-empty strings of an array field, or an empty list.</summary>
        /// <param name="e">The object.</param>
        /// <param name="name">The field.</param>
        /// <returns>The strings.</returns>
        public static List<string> Strings(JsonElement e, string name)
        {
            var list = new List<string>();
            if (e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in v.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.String && item.GetString() is { Length: > 0 } s)
                    {
                        list.Add(s);
                    }
                }
            }

            return list;
        }
    }
}
