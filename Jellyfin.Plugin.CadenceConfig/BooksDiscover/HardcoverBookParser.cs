using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using static Jellyfin.Plugin.CadenceConfig.BooksDiscover.HardcoverJson;
using static Jellyfin.Plugin.CadenceConfig.Scores.JsonFields;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>
    /// Reads Hardcover's GraphQL responses into <see cref="CatalogBook"/>s: <c>data.books</c> (full book rows),
    /// <c>data.books_by_pk</c>, <c>data.books_trending.ids</c>, and the Typesense hits of <c>data.search.results</c>
    /// (book or author documents). A GraphQL error body or a missing field reads as nothing. Pure.
    /// </summary>
    public static class HardcoverBookParser
    {
        private const string PageRoot = "https://hardcover.app/books/";

        /// <summary>The books under <c>data.books</c>, in Hardcover's order; null when the response carries no such list (an error body).</summary>
        /// <param name="body">The response JSON.</param>
        /// <returns>The books, or null.</returns>
        public static IReadOnlyList<CatalogBook>? Books(string body)
        {
            using var doc = JsonDocument.Parse(body);
            if (Data(doc) is not { } data || !data.TryGetProperty("books", out var books) || books.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            return books.EnumerateArray().Select(Book).OfType<CatalogBook>().ToList();
        }

        /// <summary>The book under <c>data.books_by_pk</c>, or null.</summary>
        /// <param name="body">The response JSON.</param>
        /// <returns>The book, or null.</returns>
        public static CatalogBook? BookByPk(string body)
        {
            using var doc = JsonDocument.Parse(body);
            return Data(doc) is { } data && data.TryGetProperty("books_by_pk", out var book) && book.ValueKind == JsonValueKind.Object ? Book(book) : null;
        }

        /// <summary>The ids under <c>data.books_trending.ids</c>, in trending order; null when absent.</summary>
        /// <param name="body">The response JSON.</param>
        /// <returns>The ids, or null.</returns>
        public static IReadOnlyList<long>? TrendingIds(string body)
        {
            using var doc = JsonDocument.Parse(body);
            if (Data(doc) is not { } data || !data.TryGetProperty("books_trending", out var trending) || !trending.TryGetProperty("ids", out var ids) || ids.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            return ids.EnumerateArray().Where(i => i.ValueKind == JsonValueKind.Number).Select(i => i.GetInt64()).ToList();
        }

        /// <summary>The book documents of a search, in Hardcover's order; null when the response carries no results.</summary>
        /// <param name="body">The response JSON.</param>
        /// <returns>The books, or null.</returns>
        public static IReadOnlyList<CatalogBook>? SearchHits(string body) =>
            Hits(body)?.Select(SearchDocument).OfType<CatalogBook>().ToList();

        /// <summary>The author ids of an author search, best match first; empty when Hardcover knows no such author, null when the response carries no results.</summary>
        /// <param name="body">The response JSON.</param>
        /// <returns>The author ids, or null.</returns>
        public static IReadOnlyList<long>? AuthorIds(string body) =>
            Hits(body)?.Select(d => Id(d, "id")).OfType<long>().ToList();

        /// <summary>Puts books back into the order of an id list (ids without a book are skipped).</summary>
        /// <param name="ids">The wanted order.</param>
        /// <param name="books">The books in any order.</param>
        /// <returns>The ordered books.</returns>
        public static IReadOnlyList<CatalogBook> InOrder(IReadOnlyList<long> ids, IReadOnlyList<CatalogBook> books)
        {
            var byKey = books.GroupBy(b => b.Key, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
            return ids
                .Select(id => byKey.GetValueOrDefault(CatalogKey.Of(BookSource.Hardcover, id.ToString(CultureInfo.InvariantCulture))))
                .OfType<CatalogBook>()
                .ToList();
        }

        /// <summary>One full book row (<see cref="HardcoverQueries.Fields"/>), or null without an id and title.</summary>
        /// <param name="b">The JSON object.</param>
        /// <returns>The book, or null.</returns>
        public static CatalogBook? Book(JsonElement b)
        {
            var id = Id(b, "id");
            var title = Str(b, "title");
            if (id == null || title.Length == 0)
            {
                return null;
            }

            var release = Str(b, "release_date");
            var author = b.TryGetProperty("contributions", out var contributions) && contributions.ValueKind == JsonValueKind.Array
                ? contributions.EnumerateArray()
                    .Select(c => c.TryGetProperty("author", out var a) && a.ValueKind == JsonValueKind.Object ? Str(a, "name") : string.Empty)
                    .FirstOrDefault(n => n.Length > 0)
                : null;
            var book = Fill(new CatalogBook(), id.Value, title, Str(b, "slug"), b, release, author);
            book.CoverUrl = Image(b, "cached_image");
            book.HasAudiobook = Present(b, "default_audio_edition_id") ? true : null;

            // Hardcover keeps the running time on the edition; the book-level field is usually null.
            book.AudioSeconds ??= b.TryGetProperty("default_audio_edition", out var edition) && edition.ValueKind == JsonValueKind.Object
                && Count(edition, "audio_seconds") is > 0 and var fromEdition
                    ? fromEdition
                    : null;
            book.Genres = Genres(b);
            book.Languages = Languages(b);
            return book;
        }

        /// <summary>One search hit document, or null without an id and title.</summary>
        /// <param name="d">The document.</param>
        /// <returns>The book, or null.</returns>
        public static CatalogBook? SearchDocument(JsonElement d)
        {
            var id = Id(d, "id");
            var title = Str(d, "title");
            if (id == null || title.Length == 0)
            {
                return null;
            }

            var authors = Strings(d, "author_names");
            var book = Fill(new CatalogBook(), id.Value, title, Str(d, "slug"), d, Str(d, "release_date"), authors.Count > 0 ? authors[0] : null);
            book.Year ??= Count(d, "release_year");
            book.CoverUrl = Image(d, "image");
            book.HasAudiobook = Bool(d, "has_audiobook");
            book.Genres = Strings(d, "genres").Take(MaxGenres).ToList();
            return book;
        }

        private static CatalogBook Fill(CatalogBook book, long id, string title, string slug, JsonElement e, string release, string? author)
        {
            var date = DateOnly.TryParseExact(release, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : (DateOnly?)null;
            book.Source = BookSource.Hardcover;
            book.Key = CatalogKey.Of(BookSource.Hardcover, id.ToString(CultureInfo.InvariantCulture));
            book.Title = title;
            book.Author = author;
            book.Year = date?.Year;
            book.ReleaseDate = date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            book.Description = Str(e, "description") is { Length: > 0 } text ? text : null;
            book.Readers = Count(e, "users_count");
            book.Rating = Num(e, "rating");
            book.RatingsCount = Count(e, "ratings_count");
            book.AudioSeconds = Count(e, "audio_seconds") is > 0 and var seconds ? seconds : null;
            book.Url = slug.Length == 0 ? null : PageRoot + slug;
            return book;
        }

        private static JsonElement? Data(JsonDocument doc) =>
            doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Object ? data : null;

        /// <summary>The hit documents of <c>data.search.results</c> (an object, or a string holding one); null when absent.</summary>
        private static List<JsonElement>? Hits(string body)
        {
            using var doc = JsonDocument.Parse(body);
            if (Data(doc) is not { } data || !data.TryGetProperty("search", out var search) || search.ValueKind != JsonValueKind.Object || Obj(search, "results") is not { } results)
            {
                return null;
            }

            if (!results.TryGetProperty("hits", out var hits) || hits.ValueKind != JsonValueKind.Array)
            {
                return new List<JsonElement>();
            }

            return hits.EnumerateArray().Select(h => (h.TryGetProperty("document", out var d) ? d : h).Clone()).ToList();
        }
    }
}
