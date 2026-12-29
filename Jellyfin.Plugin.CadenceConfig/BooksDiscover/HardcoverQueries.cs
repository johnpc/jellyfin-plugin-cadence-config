using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Jellyfin.Plugin.CadenceConfig.BooksDiscover
{
    /// <summary>
    /// The GraphQL Hardcover is asked, spelled out and verified against the live API. Text searches go
    /// through a variable (<c>$q</c>); dates and ids are formatted here, never taken from a client. Hardcover
    /// does not permit <c>_ilike</c>, so an author is resolved through its search index, and every date
    /// range ends today so announced-but-unreleased books ("The Doors of Stone", 2030) never appear. Pure.
    /// </summary>
    public static class HardcoverQueries
    {
        /// <summary>The book fields every list reads.</summary>
        public const string Fields = "id title slug release_date users_count rating ratings_count description default_audio_edition_id audio_seconds default_audio_edition { audio_seconds } editions(limit: 6) { language { code2 } } cached_image cached_tags contributions { author { name } }";

        /// <summary>Book search: Typesense hits under <c>data.search.results</c>.</summary>
        public const string Search = "query Cadence($q: String!) { search(query: $q, query_type: \"book\", per_page: 20) { results } }";

        /// <summary>Author search: the best-matching author's id.</summary>
        public const string AuthorSearch = "query Cadence($q: String!) { search(query: $q, query_type: \"author\", per_page: 1) { results } }";

        /// <summary>How far back trending looks.</summary>
        public const int TrendingDays = 30;

        /// <summary>How far back a popular new release may have come out.</summary>
        public const int PopularNewDays = 60;

        /// <summary>How far back an author's new books may have come out.</summary>
        public const int AuthorDays = 365;

        /// <summary>The trending book ids of the last <see cref="TrendingDays"/> days.</summary>
        /// <param name="today">Today.</param>
        /// <returns>The query.</returns>
        public static string Trending(DateOnly today) =>
            $"query {{ books_trending(from: \"{Iso(today.AddDays(-TrendingDays))}\", to: \"{Iso(today)}\", limit: 30, offset: 0) {{ ids error }} }}";

        /// <summary>The books with those ids (Hardcover returns them in its own order; callers restore the trending order).</summary>
        /// <param name="ids">The book ids.</param>
        /// <returns>The query.</returns>
        public static string BooksByIds(IEnumerable<long> ids) =>
            $"query {{ books(where: {{id: {{_in: [{string.Join(", ", ids.Select(i => i.ToString(CultureInfo.InvariantCulture)))}]}}}}) {{ {Fields} }} }}";

        /// <summary>The most-read books released in the last <see cref="PopularNewDays"/> days, up to today.</summary>
        /// <param name="today">Today.</param>
        /// <returns>The query.</returns>
        public static string PopularNew(DateOnly today) =>
            $"query {{ books(limit: 30, order_by: {{users_count: desc}}, where: {{release_date: {{_gte: \"{Iso(today.AddDays(-PopularNewDays))}\", _lte: \"{Iso(today)}\"}}}}) {{ {Fields} }} }}";

        /// <summary>An author's six newest books of the last <see cref="AuthorDays"/> days, up to today.</summary>
        /// <param name="authorId">Hardcover's author id.</param>
        /// <param name="today">Today.</param>
        /// <returns>The query.</returns>
        public static string BooksByAuthor(long authorId, DateOnly today) =>
            $"query {{ books(limit: 6, order_by: {{release_date: desc}}, where: {{contributions: {{author_id: {{_eq: {authorId.ToString(CultureInfo.InvariantCulture)}}}}}, release_date: {{_gte: \"{Iso(today.AddDays(-AuthorDays))}\", _lte: \"{Iso(today)}\"}}}}) {{ {Fields} }} }}";

        /// <summary>One book by id.</summary>
        /// <param name="id">Hardcover's book id.</param>
        /// <returns>The query.</returns>
        public static string Book(long id) =>
            $"query {{ books_by_pk(id: {id.ToString(CultureInfo.InvariantCulture)}) {{ {Fields} }} }}";

        private static string Iso(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}
