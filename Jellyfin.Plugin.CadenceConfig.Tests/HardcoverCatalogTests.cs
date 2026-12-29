using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.BooksDiscover;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class HardcoverCatalogTests
    {
        private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-29T12:00:00Z", System.Globalization.CultureInfo.InvariantCulture);
        private const string Book1 = """{"id":1,"title":"One","slug":"one","release_date":"2026-11-01","default_audio_edition_id":11}""";
        private const string Book2 = """{"id":2,"title":"Two","slug":"two","release_date":"2026-12-01","default_audio_edition_id":22}""";

        private static HardcoverCatalog CatalogFor(ScoreHttpFixture http, string? token = "tok") =>
            new(http.Factory(), () => token, () => Now, NullLogger<HardcoverCatalog>.Instance);

        /// <summary>The GraphQL text of a posted body (JsonContent escapes quotes, so compare the decoded string).</summary>
        private static string Query(string body)
        {
            using var doc = System.Text.Json.JsonDocument.Parse(body);
            return doc.RootElement.GetProperty("query").GetString()!;
        }

        private static string Variable(string body)
        {
            using var doc = System.Text.Json.JsonDocument.Parse(body);
            return doc.RootElement.GetProperty("variables").GetProperty("q").GetString()!;
        }

        [Fact]
        public async Task Trending_ReadsIdsThenBooks_InTrendingOrder_WithTheBearerToken()
        {
            var http = new ScoreHttpFixture();
            http.Enqueue("""{"data":{"books_trending":{"ids":[2,1]}}}""");
            http.Enqueue("{\"data\":{\"books\":[" + Book1 + "," + Book2 + "]}}");

            var books = (await CatalogFor(http).TrendingAsync(CancellationToken.None))!;

            books.Should().HaveCount(2);
            books[0].Key.Should().Be("hc:2");
            books[1].Key.Should().Be("hc:1");
            http.Requests.Should().HaveCount(2);
            http.Requests[0].RequestUri!.AbsoluteUri.Should().Be("https://api.hardcover.app/v1/graphql");
            http.Requests[0].Headers.Authorization!.ToString().Should().Be("Bearer tok");
            Query(http.Bodies[0]).Should().Contain("books_trending(from: \"2026-11-29\", to: \"2026-12-29\"");
            Query(http.Bodies[1]).Should().Contain("_in: [2, 1]");
        }

        [Fact]
        public async Task Trending_EmptyIds_IsEmpty_NotNull_AndErrorBodyIsNull()
        {
            var http = new ScoreHttpFixture();
            http.Enqueue("""{"data":{"books_trending":{"ids":[]}}}""");
            (await CatalogFor(http).TrendingAsync(CancellationToken.None)).Should().BeEmpty();
            http.Requests.Should().HaveCount(1, "no books query for no ids");

            http.Enqueue("""{"errors":[{"message":"nope"}]}""");
            (await CatalogFor(http).TrendingAsync(CancellationToken.None)).Should().BeNull();
        }

        [Fact]
        public async Task PopularNew_AndSearch_AndGet()
        {
            var http = new ScoreHttpFixture();
            http.Enqueue("{\"data\":{\"books\":[" + Book2 + "]}}");
            http.Enqueue("""{"data":{"search":{"results":{"hits":[{"document":{"id":"9","title":"Hit","author_names":["A"]}}]}}}}""");
            http.Enqueue("""{"data":{"books":[{"id":9,"title":"Hit","audio_seconds":3600}]}}""");
            http.Enqueue("{\"data\":{\"books_by_pk\":" + Book1 + "}}");
            var catalog = CatalogFor(http);

            (await catalog.PopularNewAsync(CancellationToken.None)).Should().ContainSingle(b => b.Key == "hc:2");
            Query(http.Bodies[0]).Should().Contain("users_count: desc").And.Contain("_lte: \"2026-12-29\"");

            var hits = await catalog.SearchAsync("hit me", CancellationToken.None);
            hits.Should().ContainSingle(b => b.Key == "hc:9").Which.AudioSeconds.Should().Be(3600, "the books-by-id follow-up fills the running time");
            Variable(http.Bodies[1]).Should().Be("hit me");
            Query(http.Bodies[1]).Should().Contain("query_type: \"book\"");
            Query(http.Bodies[2]).Should().Contain("_in: [9]");

            (await catalog.GetAsync("1", CancellationToken.None))!.Title.Should().Be("One");
            Query(http.Bodies[3]).Should().Contain("books_by_pk(id: 1)");

            (await catalog.GetAsync("not-a-number", CancellationToken.None)).Should().BeNull();
            (await catalog.GetAsync("-1", CancellationToken.None)).Should().BeNull();
            http.Requests.Should().HaveCount(4, "bad ids are never sent");
        }

        [Fact]
        public async Task ByAuthor_RemembersTheAuthorId_SoARepeatScanAsksOnce()
        {
            var http = new ScoreHttpFixture();
            http.Enqueue("""{"data":{"search":{"results":{"hits":[{"document":{"id":"771","name":"Andy Weir"}}]}}}}""");
            http.Enqueue("{\"data\":{\"books\":[" + Book1 + "]}}");
            http.Enqueue("{\"data\":{\"books\":[" + Book1 + "]}}");
            var catalog = CatalogFor(http);

            (await catalog.ByAuthorAsync("Andy Weir", CancellationToken.None)).Should().ContainSingle();
            (await catalog.ByAuthorAsync("andy weir", CancellationToken.None)).Should().ContainSingle();

            http.Requests.Should().HaveCount(3, "one author lookup, then one books read per scan");
            Query(http.Bodies[2]).Should().Contain("author_id: {_eq: 771}");
        }

        [Fact]
        public async Task RateLimited_PausesEveryHardcoverRead_InsteadOfBurningTheLimit()
        {
            var http = new ScoreHttpFixture();
            http.Enqueue(System.Net.HttpStatusCode.TooManyRequests);
            var catalog = CatalogFor(http);

            (await catalog.PopularNewAsync(CancellationToken.None)).Should().BeNull();
            (await catalog.TrendingAsync(CancellationToken.None)).Should().BeNull("paused: not even asked");
            (await catalog.ByAuthorAsync("A", CancellationToken.None)).Should().BeNull();
            http.Requests.Should().HaveCount(1, "the 429 is the only request that went out");
        }

        [Fact]
        public async Task ByAuthor_ResolvesTheAuthorIdThenReadsTheirBooks()
        {
            var http = new ScoreHttpFixture();
            http.Enqueue("""{"data":{"search":{"results":{"hits":[{"document":{"id":"771","name":"Andy Weir"}}]}}}}""");
            http.Enqueue("{\"data\":{\"books\":[" + Book1 + "]}}");

            var books = (await CatalogFor(http).ByAuthorAsync("Andy Weir", CancellationToken.None))!;

            books.Should().ContainSingle(b => b.Title == "One");
            Query(http.Bodies[0]).Should().Contain("query_type: \"author\"");
            Variable(http.Bodies[0]).Should().Be("Andy Weir");
            Query(http.Bodies[1]).Should().Contain("author_id: {_eq: 771}").And.Contain("_gte: \"2025-12-29\"");
        }

        [Fact]
        public async Task ByAuthor_UnknownAuthor_IsEmpty_NotAFailure()
        {
            var http = new ScoreHttpFixture();
            http.Enqueue("""{"data":{"search":{"results":{"hits":[]}}}}""");

            (await CatalogFor(http).ByAuthorAsync("Nobody", CancellationToken.None)).Should().BeEmpty();
            http.Requests.Should().HaveCount(1);
        }

        [Fact]
        public async Task EveryFailure_IsNull_SoOpenLibraryCanAnswer()
        {
            var noToken = new ScoreHttpFixture();
            (await CatalogFor(noToken, " ").SearchAsync("x", CancellationToken.None)).Should().BeNull();
            CatalogFor(noToken, " ").IsConfigured.Should().BeFalse();
            noToken.Requests.Should().BeEmpty("nothing is asked without a token");

            var unauthorized = new ScoreHttpFixture();
            unauthorized.Enqueue(HttpStatusCode.Unauthorized);
            (await CatalogFor(unauthorized).PopularNewAsync(CancellationToken.None)).Should().BeNull();

            var garbage = new ScoreHttpFixture();
            garbage.Enqueue("<html>");
            (await CatalogFor(garbage).SearchAsync("x", CancellationToken.None)).Should().BeNull();

            var garbageAuthor = new ScoreHttpFixture();
            garbageAuthor.Enqueue("<html>");
            (await CatalogFor(garbageAuthor).ByAuthorAsync("x", CancellationToken.None)).Should().BeNull();

            var offline = new ScoreHttpFixture { Offline = true };
            (await CatalogFor(offline).TrendingAsync(CancellationToken.None)).Should().BeNull();
            CatalogFor(offline).IsConfigured.Should().BeTrue();
        }
    }
}
