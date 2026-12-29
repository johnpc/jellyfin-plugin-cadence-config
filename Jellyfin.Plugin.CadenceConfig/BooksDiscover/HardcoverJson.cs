using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using static Jellyfin.Plugin.CadenceConfig.Scores.JsonFields;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>
    /// Defensive readers over Hardcover's loosely typed fields: <c>cached_image</c> and <c>cached_tags</c> are
    /// JSON objects that some responses serialise as strings, <c>results</c> likewise. A field of an unexpected
    /// shape reads as absent, never throws. Pure.
    /// </summary>
    public static class HardcoverJson
    {
        /// <summary>How many genres a card carries at most.</summary>
        public const int MaxGenres = 3;

        /// <summary>A field as a JSON object: the object itself, or a string holding one parsed; null otherwise.</summary>
        /// <param name="e">The parent.</param>
        /// <param name="name">The field.</param>
        /// <returns>The object, or null.</returns>
        public static JsonElement? Obj(JsonElement e, string name)
        {
            if (!e.TryGetProperty(name, out var v))
            {
                return null;
            }

            if (v.ValueKind == JsonValueKind.Object)
            {
                return v;
            }

            if (v.ValueKind != JsonValueKind.String)
            {
                return null;
            }

            try
            {
                using var inner = JsonDocument.Parse(v.GetString() ?? string.Empty);
                return inner.RootElement.ValueKind == JsonValueKind.Object ? inner.RootElement.Clone() : null;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        /// <summary>The cover URL out of <c>cached_image</c> / <c>image</c> (<c>{ url }</c>), or a bare URL string; null for none.</summary>
        /// <param name="e">The book.</param>
        /// <param name="name">The image field.</param>
        /// <returns>The URL, or null.</returns>
        public static string? Image(JsonElement e, string name)
        {
            var obj = Obj(e, name);
            if (obj is { } o)
            {
                var url = Str(o, "url");
                return url.Length == 0 ? null : url;
            }

            var bare = Str(e, name);
            return bare.StartsWith("http", System.StringComparison.OrdinalIgnoreCase) ? bare : null;
        }

        /// <summary>The <c>code2</c> of every listed edition's language — distinct, lower-case — or empty when none is named.</summary>
        /// <param name="e">The book element.</param>
        /// <returns>The language codes.</returns>
        public static IReadOnlyList<string> Languages(JsonElement e)
        {
            if (!e.TryGetProperty("editions", out var editions) || editions.ValueKind != JsonValueKind.Array)
            {
                return Array.Empty<string>();
            }

            return editions.EnumerateArray()
                .Select(ed => ed.TryGetProperty("language", out var l) && l.ValueKind == JsonValueKind.Object ? Str(l, "code2") : string.Empty)
                .Where(c => c.Length > 0)
                .Select(c => c.ToLowerInvariant())
                .Distinct(StringComparer.Ordinal)
                .ToList();
        }

        /// <summary>Up to <see cref="MaxGenres"/> genre names out of <c>cached_tags.Genre[].tag</c>.</summary>
        /// <param name="e">The book.</param>
        /// <returns>The genres.</returns>
        public static IReadOnlyList<string> Genres(JsonElement e)
        {
            var list = new List<string>();
            if (Obj(e, "cached_tags") is not { } tags || !tags.TryGetProperty("Genre", out var genres) || genres.ValueKind != JsonValueKind.Array)
            {
                return list;
            }

            foreach (var g in genres.EnumerateArray())
            {
                var name = g.ValueKind == JsonValueKind.String ? g.GetString() ?? string.Empty : Str(g, "tag");
                if (name.Length > 0 && !list.Contains(name))
                {
                    list.Add(name);
                }

                if (list.Count == MaxGenres)
                {
                    break;
                }
            }

            return list;
        }

        /// <summary>An integer field, or null (Hardcover sometimes sends counts as floats).</summary>
        /// <param name="e">The object.</param>
        /// <param name="name">The field.</param>
        /// <returns>The value, or null.</returns>
        public static int? Count(JsonElement e, string name) => Num(e, name) is { } n ? (int)System.Math.Round(n) : null;

        /// <summary>An id field: a number, or a numeric string as Typesense documents carry them; null otherwise.</summary>
        /// <param name="e">The object.</param>
        /// <param name="name">The field.</param>
        /// <returns>The id, or null.</returns>
        public static long? Id(JsonElement e, string name)
        {
            if (!e.TryGetProperty(name, out var v))
            {
                return null;
            }

            if (v.ValueKind == JsonValueKind.Number && v.TryGetInt64(out var n))
            {
                return n;
            }

            return v.ValueKind == JsonValueKind.String && long.TryParse(v.GetString(), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var parsed) ? parsed : null;
        }

        /// <summary>A boolean field, or null.</summary>
        /// <param name="e">The object.</param>
        /// <param name="name">The field.</param>
        /// <returns>The value, or null.</returns>
        public static bool? Bool(JsonElement e, string name) =>
            e.TryGetProperty(name, out var v) && v.ValueKind is JsonValueKind.True or JsonValueKind.False ? v.GetBoolean() : null;

        /// <summary>Whether a field is present and not null (e.g. <c>default_audio_edition_id</c>).</summary>
        /// <param name="e">The object.</param>
        /// <param name="name">The field.</param>
        /// <returns>True when set.</returns>
        public static bool Present(JsonElement e, string name) =>
            e.TryGetProperty(name, out var v) && v.ValueKind is not (JsonValueKind.Null or JsonValueKind.Undefined);
    }
}
