using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using static Jellyfin.Plugin.CadenceConfig.Scores.JsonFields;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>
    /// Reads Open Library's JSON into <see cref="CatalogBook"/>s: the <c>docs</c> of a search, the <c>works</c>
    /// of the trending list, and a single <c>works/{key}.json</c> whose description is a string or a
    /// <c>{ type, value }</c> object. Tolerant — a field of the wrong shape reads as absent. Pure.
    /// </summary>
    public static class OpenLibraryWorkParser
    {
        private const string WorksPrefix = "/works/";
        private const string CoverRoot = "https://covers.openlibrary.org/b/id/";

        /// <summary>The medium (-M) cover URL for a cover id, or null for none.</summary>
        /// <param name="coverId">Open Library's <c>cover_i</c>.</param>
        /// <returns>The URL, or null.</returns>
        public static string? CoverOf(long? coverId) =>
            coverId is > 0 ? $"{CoverRoot}{coverId.Value.ToString(CultureInfo.InvariantCulture)}-M.jpg" : null;

        /// <summary>The works listed under an array field (<c>docs</c> for search, <c>works</c> for trending). Entries without a title or key are skipped.</summary>
        /// <param name="body">The JSON body.</param>
        /// <param name="listField">The array field.</param>
        /// <returns>The works in Open Library's order.</returns>
        public static IReadOnlyList<CatalogBook> ParseList(string body, string listField)
        {
            var list = new List<CatalogBook>();
            using var doc = JsonDocument.Parse(body);
            if (!doc.RootElement.TryGetProperty(listField, out var items) || items.ValueKind != JsonValueKind.Array)
            {
                return list;
            }

            foreach (var item in items.EnumerateArray())
            {
                var work = ParseEntry(item);
                if (work != null)
                {
                    list.Add(work);
                }
            }

            return list;
        }

        /// <summary>One search/trending entry, or null when it lacks a key or title.</summary>
        /// <param name="item">The JSON object.</param>
        /// <returns>The work, or null.</returns>
        public static CatalogBook? ParseEntry(JsonElement item)
        {
            var key = StripKey(Str(item, "key"));
            var title = Str(item, "title");
            if (key.Length == 0 || title.Length == 0)
            {
                return null;
            }

            var authors = Strings(item, "author_name");
            return new CatalogBook
            {
                Source = BookSource.OpenLibrary,
                Key = CatalogKey.Of(BookSource.OpenLibrary, key),
                Title = title,
                Author = authors.Count > 0 ? authors[0] : null,
                CoverUrl = CoverOf(Int64(item, "cover_i")),
                Year = (int?)Int64(item, "first_publish_year"),
                Url = "https://openlibrary.org/works/" + key,
            };
        }

        /// <summary>A <c>works/{key}.json</c> body: title, description (string or <c>{ value }</c>), first cover. Authors there are keys, not names, so <see cref="CatalogBook.Author"/> stays null.</summary>
        /// <param name="body">The JSON body.</param>
        /// <param name="key">The bare work key the body was fetched for.</param>
        /// <returns>The work, or null when the body has no title.</returns>
        public static CatalogBook? ParseWork(string body, string key)
        {
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object || Str(root, "title").Length == 0)
            {
                return null;
            }

            return new CatalogBook
            {
                Source = BookSource.OpenLibrary,
                Key = CatalogKey.Of(BookSource.OpenLibrary, key),
                Title = Str(root, "title"),
                CoverUrl = CoverOf(FirstCover(root)),
                Description = Description(root),
                Url = "https://openlibrary.org/works/" + key,
            };
        }

        /// <summary>The work key without the <c>/works/</c> prefix.</summary>
        /// <param name="key">The key as Open Library writes it.</param>
        /// <returns>The bare key.</returns>
        public static string StripKey(string key) =>
            key.StartsWith(WorksPrefix, StringComparison.Ordinal) ? key[WorksPrefix.Length..] : key;

        private static string? Description(JsonElement root)
        {
            if (!root.TryGetProperty("description", out var d))
            {
                return null;
            }

            var text = d.ValueKind switch
            {
                JsonValueKind.String => d.GetString(),
                JsonValueKind.Object => Str(d, "value"),
                _ => null,
            };
            return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        }

        private static long? FirstCover(JsonElement root)
        {
            if (!root.TryGetProperty("covers", out var covers) || covers.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            foreach (var c in covers.EnumerateArray())
            {
                if (c.ValueKind == JsonValueKind.Number && c.TryGetInt64(out var id) && id > 0)
                {
                    return id;
                }
            }

            return null;
        }

        private static long? Int64(JsonElement e, string name) =>
            e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt64(out var n) ? n : null;
    }
}
