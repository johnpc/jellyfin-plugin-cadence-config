using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.BooksDiscover;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class OpenLibraryCatalogTests
    {
        private const string Fields = "key,title,author_name,cover_i,first_publish_year";

        private sealed class StubHandler : HttpMessageHandler
        {
            private readonly IReadOnlyDictionary<string, string> _byUrl;

            public StubHandler(IReadOnlyDictionary<string, string> byUrl) => _byUrl = byUrl;

            public List<string> Requested { get; } = new();

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                var url = request.RequestUri!.AbsoluteUri;
                Requested.Add(url);
                if (url.Contains("offline", System.StringComparison.Ordinal))
                {
                    throw new HttpRequestException("offline");
                }

                return Task.FromResult(_byUrl.TryGetValue(url, out var body)
                    ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json") }
                    : new HttpResponseMessage(HttpStatusCode.InternalServerError));
            }
        }

        private static (OpenLibraryCatalog Catalog, StubHandler Handler) CatalogFor(IReadOnlyDictionary<string, string> byUrl)
        {
            var handler = new StubHandler(byUrl);
            var factory = Substitute.For<IHttpClientFactory>();
            factory.CreateClient(Arg.Any<string>()).Returns(_ => new HttpClient(handler));
            return (new OpenLibraryCatalog(factory, NullLogger<OpenLibraryCatalog>.Instance), handler);
        }

        [Fact]
        public async Task Trending_Search_ByAuthor_HitTheirUrls()
        {
            var (catalog, handler) = CatalogFor(new Dictionary<string, string>
            {
                ["https://openlibrary.org/trending/weekly.json?limit=30"] = """{"works":[{"key":"/works/OL1W","title":"Trending"}]}""",
                [$"https://openlibrary.org/search.json?q=hail%20mary&limit=20&fields={Fields}"] = """{"docs":[{"key":"/works/OL2W","title":"Project Hail Mary"}]}""",
                [$"https://openlibrary.org/search.json?author=Andy%20Weir&sort=new&limit=6&fields={Fields}"] = """{"docs":[{"key":"/works/OL3W","title":"Newest","first_publish_year":2026}]}""",
            });

            (await catalog.TrendingAsync(CancellationToken.None)).Should().ContainSingle(w => w.Title == "Trending");
            (await catalog.SearchAsync("hail mary", CancellationToken.None)).Should().ContainSingle(w => w.Key == "ol:OL2W");
            (await catalog.ByAuthorAsync("Andy Weir", CancellationToken.None)).Should().ContainSingle(w => w.Year == 2026);
            (await catalog.PopularNewAsync(CancellationToken.None)).Should().BeNull("Open Library has no popularity list");
            handler.Requested.Should().HaveCount(3);
        }

        [Fact]
        public async Task Get_ReadsTheWorkThenItsSearchEntryForAuthorCoverAndYear()
        {
            var (catalog, handler) = CatalogFor(new Dictionary<string, string>
            {
                ["https://openlibrary.org/works/OL1W.json"] = """{"key":"/works/OL1W","title":"Dune","description":{"value":"Spice."}}""",
                [$"https://openlibrary.org/search.json?q=key%3A%2Fworks%2FOL1W&limit=1&fields={Fields}"] = """{"docs":[{"key":"/works/OL1W","title":"Dune","author_name":["Frank Herbert"],"cover_i":99,"first_publish_year":1965}]}""",
                ["https://openlibrary.org/works/OL2W.json"] = """{"title":"Lonely"}""",
            });

            var dune = (await catalog.GetAsync("OL1W", CancellationToken.None))!;
            dune.Key.Should().Be("ol:OL1W");
            dune.Description.Should().Be("Spice.");
            dune.Author.Should().Be("Frank Herbert");
            dune.CoverUrl.Should().Be("https://covers.openlibrary.org/b/id/99-M.jpg");
            dune.Year.Should().Be(1965);

            var lonely = (await catalog.GetAsync("OL2W", CancellationToken.None))!;
            lonely.Title.Should().Be("Lonely");
            lonely.Author.Should().BeNull("the search entry failed (HTTP 500) — the work still answers");

            (await catalog.GetAsync("OL404W", CancellationToken.None)).Should().BeNull("HTTP 500 on the work");
            (await catalog.GetAsync("../etc", CancellationToken.None)).Should().BeNull("not a work key");
            (await catalog.GetAsync("hc:1", CancellationToken.None)).Should().BeNull();
            handler.Requested.Should().NotContain(u => u.Contains("etc", System.StringComparison.Ordinal));
        }

        [Fact]
        public async Task EveryFailure_IsNull_NeverThrows()
        {
            var (catalog, _) = CatalogFor(new Dictionary<string, string>
            {
                [$"https://openlibrary.org/search.json?q=garbage&limit=20&fields={Fields}"] = "<html>not json</html>",
            });

            (await catalog.TrendingAsync(CancellationToken.None)).Should().BeNull("HTTP 500");
            (await catalog.SearchAsync("garbage", CancellationToken.None)).Should().BeNull("bad JSON");
            (await catalog.SearchAsync("offline", CancellationToken.None)).Should().BeNull("network error");
        }

        [Theory]
        [InlineData("OL27448W", true)]
        [InlineData("OL1W", true)]
        [InlineData("OL27448M", false)]
        [InlineData("27448", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        public void IsWorkKey_AcceptsOnlyBareWorkKeys(string? key, bool expected)
        {
            OpenLibraryCatalog.IsWorkKey(key).Should().Be(expected);
        }
    }
}
