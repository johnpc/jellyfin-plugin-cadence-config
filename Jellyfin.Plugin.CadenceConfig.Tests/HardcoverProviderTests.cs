using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Scores;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class HardcoverProviderTests
    {
        /// <summary>The shape Hardcover's GraphQL search returns: Typesense hits under data.search.results.</summary>
        private const string Body = """
            {"data":{"search":{"results":{"found":2,"hits":[
              {"document":{"title":"Project Hail Mary","author_names":["Andy Weir"],"rating":4.48,"ratings_count":21345,"slug":"project-hail-mary","release_year":2021}},
              {"document":{"title":"The Martian","author_names":["Andy Weir"],"rating":4.3,"ratings_count":30000,"slug":"the-martian","series_names":["Weirverse"],"featured_series":{}}},
              {"document":{"title":"Death's End","author_names":["Cixin Liu"],"rating":4.3,"ratings_count":1953,"slug":"deaths-end","series_names":["Remembrance of Earth's Past"],"featured_series":{"position":3.0,"series":{"name":"Remembrance of Earth's Past"}}}},
              {"document":{"author_names":["Nobody"],"rating":1}}
            ]}}}}
            """;

        [Fact]
        public void Parse_ReadsHitsAndSkipsTitlelessOnes()
        {
            var hits = HardcoverProvider.Parse(Body);

            hits.Should().HaveCount(3);
            hits[0].Should().BeEquivalentTo(new ScoreCandidate("Project Hail Mary", new[] { "Andy Weir" }, 4.48, 21345, "https://hardcover.app/books/project-hail-mary", HasSeriesInfo: true));
            hits[0].IsCompilation.Should().BeNull("the trimmed body carries no compilation flag");
            hits[0].SeriesName.Should().BeNull("no series on the hit");
            hits[1].Count.Should().Be(30000);
            hits[1].SeriesName.Should().Be("Weirverse", "series_names is the fallback when nothing is featured");
            hits[1].SeriesPosition.Should().BeNull();
            hits[2].SeriesName.Should().Be("Remembrance of Earth's Past");
            hits[2].SeriesPosition.Should().Be(3.0);
        }

        [Fact]
        public void Parse_AcceptsResultsSerialisedAsAString_AndEmptyShapes()
        {
            var asString = """{"data":{"search":{"results":"{\"hits\":[{\"document\":{\"title\":\"Dune\",\"rating\":4.1,\"ratings_count\":9}}]}"}}}""";
            HardcoverProvider.Parse(asString).Should().ContainSingle(c => c.Title == "Dune" && c.Url == "https://hardcover.app");

            HardcoverProvider.Parse("""{"errors":[{"message":"nope"}]}""").Should().BeEmpty();
            HardcoverProvider.Parse("""{"data":{"search":{"results":{"found":0}}}}""").Should().BeEmpty();
            HardcoverProvider.Parse("""{"data":{"search":{"results":[]}}}""").Should().BeEmpty();
        }

        [Fact]
        public async Task Search_SendsTheBearerTokenAndTheTitleWithAuthor()
        {
            var http = new ScoreHttpFixture();
            http.Enqueue(Body);
            var provider = new HardcoverProvider(http.Factory(), () => " tok ");

            provider.IsConfigured.Should().BeTrue();
            var hits = await provider.SearchAsync("Project Hail Mary", "Andy Weir", CancellationToken.None);

            hits.Should().HaveCount(3);
            http.Requests[0].RequestUri!.ToString().Should().Be("https://api.hardcover.app/v1/graphql");
            http.Requests[0].Headers.Authorization!.ToString().Should().Be("Bearer tok");
            http.Bodies[0].Should().Contain("\"q\":\"Project Hail Mary Andy Weir\"").And.Contain("query_type: \\u0022book\\u0022");
        }

        [Fact]
        public async Task Search_WithoutAToken_MakesNoRequest()
        {
            var http = new ScoreHttpFixture();
            var provider = new HardcoverProvider(http.Factory(), () => null);

            provider.IsConfigured.Should().BeFalse();
            (await provider.SearchAsync("Dune", string.Empty, CancellationToken.None)).Should().BeEmpty();
            http.Requests.Should().BeEmpty();
        }

        [Fact]
        public async Task Search_OmitsAnEmptyAuthor()
        {
            var http = new ScoreHttpFixture();
            http.Enqueue(Body);
            await new HardcoverProvider(http.Factory(), () => "t").SearchAsync("Dune", string.Empty, CancellationToken.None);

            http.Bodies[0].Should().Contain("\"q\":\"Dune\"");
        }

        [Fact]
        public async Task Search_TurnsA429IntoARetryAfter()
        {
            var http = new ScoreHttpFixture();
            http.Enqueue(HttpStatusCode.TooManyRequests, TimeSpan.FromSeconds(12));
            var act = () => new HardcoverProvider(http.Factory(), () => "t").SearchAsync("Dune", string.Empty, CancellationToken.None);

            (await act.Should().ThrowAsync<ScoreProviderException>()).Which.RetryAfter.Should().Be(TimeSpan.FromSeconds(12));
        }

        [Fact]
        public async Task Search_ThrowsOnErrorsAndNetworkFailures_WithoutARetryAfter()
        {
            var http = new ScoreHttpFixture();
            http.Enqueue(HttpStatusCode.Forbidden);
            var provider = new HardcoverProvider(http.Factory(), () => "t");

            (await provider.Invoking(p => p.SearchAsync("Dune", string.Empty, CancellationToken.None)).Should().ThrowAsync<ScoreProviderException>()).Which.RetryAfter.Should().BeNull();

            http.Offline = true;
            await provider.Invoking(p => p.SearchAsync("Dune", string.Empty, CancellationToken.None)).Should().ThrowAsync<ScoreProviderException>();
        }

        [Fact]
        public async Task Search_ThrowsOnAnUnparseableBody()
        {
            var http = new ScoreHttpFixture();
            http.Enqueue("not json");

            await new HardcoverProvider(http.Factory(), () => "t").Invoking(p => p.SearchAsync("Dune", string.Empty, CancellationToken.None))
                .Should().ThrowAsync<ScoreProviderException>();
        }
    }
}
