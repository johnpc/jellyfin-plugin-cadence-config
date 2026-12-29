using System;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.BooksDiscover;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class HardcoverQueriesTests
    {
        private static readonly DateOnly Today = new(2026, 12, 29);

        [Fact]
        public void Trending_SpansTheLastThirtyDaysUpToToday()
        {
            HardcoverQueries.Trending(Today).Should().Be("query { books_trending(from: \"2026-11-29\", to: \"2026-12-29\", limit: 30, offset: 0) { ids error } }");
        }

        [Fact]
        public void BooksByIds_ListsTheIds_WithEveryField()
        {
            var q = HardcoverQueries.BooksByIds(new long[] { 3, 1, 2 });

            q.Should().StartWith("query { books(where: {id: {_in: [3, 1, 2]}}) { ");
            q.Should().Contain(HardcoverQueries.Fields);
            HardcoverQueries.Fields.Should().Contain("cached_image").And.Contain("cached_tags").And.Contain("contributions { author { name } }").And.Contain("default_audio_edition_id");
        }

        [Fact]
        public void PopularNew_EndsToday_SoAnnouncedBooksNeverAppear()
        {
            HardcoverQueries.PopularNew(Today).Should().Contain("order_by: {users_count: desc}")
                .And.Contain("release_date: {_gte: \"2026-10-30\", _lte: \"2026-12-29\"}");
        }

        [Fact]
        public void BooksByAuthor_UsesTheIdNotTheName_AndEndsToday()
        {
            var q = HardcoverQueries.BooksByAuthor(12345, Today);

            q.Should().Contain("contributions: {author_id: {_eq: 12345}}")
                .And.Contain("release_date: {_gte: \"2025-12-29\", _lte: \"2026-12-29\"}")
                .And.Contain("order_by: {release_date: desc}")
                .And.NotContain("_ilike");
        }

        [Fact]
        public void Book_SearchAndAuthorSearch_AreParameterised()
        {
            HardcoverQueries.Book(42).Should().StartWith("query { books_by_pk(id: 42) { ");
            HardcoverQueries.Search.Should().Contain("$q: String!").And.Contain("query_type: \"book\"").And.Contain("per_page: 20");
            HardcoverQueries.AuthorSearch.Should().Contain("query_type: \"author\"").And.Contain("per_page: 1");
        }
    }
}
