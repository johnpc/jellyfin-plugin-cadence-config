using System.Net;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Scores;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class OpenLibraryProviderTests
    {
        /// <summary>Recorded from openlibrary.org/search.json?title=project+hail+mary&amp;author=weir (2026-12-28), trimmed.</summary>
        private const string Body = """
            {"numFound":2,"start":0,"docs":[
              {"author_name":["Andy Weir"],"first_publish_year":2021,"key":"/works/OL20930183W","title":"Project Hail Mary","ratings_average":4.548837,"ratings_count":215},
              {"author_name":["Andy Weir"],"key":"/works/OL1W","title":"The Martian / Artemis / Project Hail Mary","ratings_average":5.0,"ratings_count":1},
              {"key":"/works/OL2W","author_name":["X"]}
            ]}
            """;

        [Fact]
        public void Parse_ReadsWorksWithTheirRatings()
        {
            var hits = OpenLibraryProvider.Parse(Body);

            hits.Should().HaveCount(2);
            hits[0].Should().BeEquivalentTo(new ScoreCandidate("Project Hail Mary", new[] { "Andy Weir" }, 4.548837, 215, "https://openlibrary.org/works/OL20930183W"));
        }

        [Fact]
        public void Parse_ToleratesMissingDocs()
        {
            OpenLibraryProvider.Parse("""{"numFound":0}""").Should().BeEmpty();
            OpenLibraryProvider.Parse("""{"docs":[{"title":"No key"}]}""").Should().ContainSingle(c => c.Url == "https://openlibrary.org" && c.Rating == null);
        }

        [Fact]
        public void SearchUrl_CarriesTitleAuthorAndTheRatingFields()
        {
            OpenLibraryProvider.SearchUrl("Death's End", "Cixin Liu").AbsoluteUri
                .Should().Be("https://openlibrary.org/search.json?title=Death%27s%20End&fields=key,title,author_name,ratings_average,ratings_count,first_publish_year&limit=5&author=Cixin%20Liu");
            OpenLibraryProvider.SearchUrl("Dune", string.Empty).AbsoluteUri.Should().NotContain("author=");
        }

        [Fact]
        public async Task Search_FetchesAndParses()
        {
            var http = new ScoreHttpFixture();
            http.Enqueue(Body);
            var provider = new OpenLibraryProvider(http.Factory());

            provider.IsConfigured.Should().BeTrue();
            provider.Source.Should().Be(ScoreSource.OpenLibrary);
            (await provider.SearchAsync("Project Hail Mary", "Andy Weir", CancellationToken.None)).Should().HaveCount(2);
            http.Requests[0].RequestUri!.Query.Should().Contain("author=Andy%20Weir");
        }

        [Fact]
        public async Task Search_FailsLoudlyOn429_500_AndOffline()
        {
            var http = new ScoreHttpFixture();
            var provider = new OpenLibraryProvider(http.Factory());

            http.Enqueue(HttpStatusCode.TooManyRequests);
            (await provider.Invoking(p => p.SearchAsync("Dune", string.Empty, CancellationToken.None)).Should().ThrowAsync<ScoreProviderException>()).Which.RetryAfter.Should().Be(System.TimeSpan.FromSeconds(60));

            http.Enqueue(HttpStatusCode.InternalServerError);
            await provider.Invoking(p => p.SearchAsync("Dune", string.Empty, CancellationToken.None)).Should().ThrowAsync<ScoreProviderException>();

            http.Offline = true;
            await provider.Invoking(p => p.SearchAsync("Dune", string.Empty, CancellationToken.None)).Should().ThrowAsync<ScoreProviderException>();
        }
    }
}
