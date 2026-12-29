using System.Text.Json;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.BooksDiscover;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class HardcoverBookParserTests
    {
        /// <summary>The shape of a <c>books { … }</c> row with the live token: cached_image and cached_tags are JSON objects.</summary>
        private const string Books = """
            {"data":{"books":[
              {"id":382700,"title":"Project Hail Mary","slug":"project-hail-mary","release_date":"2021-05-04","users_count":61234,"rating":4.48,"ratings_count":21345,
               "description":"Ryland Grace wakes up.","default_audio_edition_id":12,"audio_seconds":null,"default_audio_edition":{"id":12,"audio_seconds":58000},"editions":[{"language":{"code2":"en"}},{"language":{"code2":"EN"}},{"language":null},{"language":{"code2":"fr"}}],
               "cached_image":{"url":"https://assets.hardcover.app/phm.jpg","width":300},
               "cached_tags":{"Genre":[{"tag":"Science Fiction","count":900},{"tag":"Fiction"},{"tag":"Adventure"},{"tag":"Space"}],"Mood":[{"tag":"adventurous"}]},
               "contributions":[{"author":{"name":"Andy Weir"}},{"author":{"name":"Ray Porter"}}]},
              {"id":2,"title":"Stringy","release_date":"2030-01-01","cached_image":"{\"url\":\"https://img/stringy.jpg\"}","cached_tags":"{\"Genre\":[\"Fantasy\"]}","contributions":[]},
              {"id":3,"title":"Bare","cached_image":"https://img/bare.jpg","cached_tags":"not json","users_count":12.0},
              {"id":4},
              {"title":"no id"}
            ]}}
            """;

        [Fact]
        public void Books_ReadsEveryField_Defensively()
        {
            var books = HardcoverBookParser.Books(Books)!;

            books.Should().HaveCount(3);
            var phm = books[0];
            phm.Source.Should().Be(BookSource.Hardcover);
            phm.Key.Should().Be("hc:382700");
            phm.Title.Should().Be("Project Hail Mary");
            phm.Author.Should().Be("Andy Weir");
            phm.CoverUrl.Should().Be("https://assets.hardcover.app/phm.jpg");
            phm.Year.Should().Be(2021);
            phm.ReleaseDate.Should().Be("2021-05-04");
            phm.Description.Should().Be("Ryland Grace wakes up.");
            phm.Readers.Should().Be(61234);
            phm.Rating.Should().Be(4.48);
            phm.RatingsCount.Should().Be(21345);
            phm.HasAudiobook.Should().BeTrue();
            phm.AudioSeconds.Should().Be(58000, "the running time lives on the default audio edition");
            phm.Languages.Should().Equal("en", "fr");
            phm.Genres.Should().Equal("Science Fiction", "Fiction", "Adventure");
            phm.Url.Should().Be("https://hardcover.app/books/project-hail-mary");

            var stringy = books[1];
            stringy.CoverUrl.Should().Be("https://img/stringy.jpg", "cached_image serialised as a string still parses");
            stringy.Genres.Should().Equal("Fantasy");
            stringy.Year.Should().Be(2030);
            stringy.Author.Should().BeNull();
            stringy.HasAudiobook.Should().BeNull("no default_audio_edition_id");
            stringy.AudioSeconds.Should().BeNull("no audio_seconds");
            stringy.Languages.Should().BeEmpty();
            stringy.Url.Should().BeNull("no slug");

            var bare = books[2];
            bare.CoverUrl.Should().Be("https://img/bare.jpg", "a bare URL string is still a cover");
            bare.Genres.Should().BeEmpty("unparseable cached_tags read as none");
            bare.Readers.Should().Be(12);
            bare.Year.Should().BeNull();
        }

        [Fact]
        public void Books_IsNull_ForErrorBodies_AndBookByPk_ReadsOne()
        {
            HardcoverBookParser.Books("""{"errors":[{"message":"field 'books' not found"}]}""").Should().BeNull();
            HardcoverBookParser.Books("""{"data":{"books":null}}""").Should().BeNull();
            HardcoverBookParser.Books("""{"data":{"books":[]}}""").Should().BeEmpty();

            HardcoverBookParser.BookByPk("""{"data":{"books_by_pk":{"id":7,"title":"Seven","slug":"seven"}}}""")!.Key.Should().Be("hc:7");
            HardcoverBookParser.BookByPk("""{"data":{"books_by_pk":null}}""").Should().BeNull();
            HardcoverBookParser.BookByPk("""{"data":{}}""").Should().BeNull();
        }

        [Fact]
        public void TrendingIds_AndInOrder()
        {
            var ids = HardcoverBookParser.TrendingIds("""{"data":{"books_trending":{"ids":[3,1,"x",2],"error":null}}}""")!;
            ids.Should().Equal(3, 1, 2);
            HardcoverBookParser.TrendingIds("""{"data":{"books_trending":{"error":"nope"}}}""").Should().BeNull();
            HardcoverBookParser.TrendingIds("""{"errors":[]}""").Should().BeNull();

            var ordered = HardcoverBookParser.InOrder(ids, new[]
            {
                new CatalogBook { Key = "hc:1", Title = "One" },
                new CatalogBook { Key = "hc:3", Title = "Three" },
                new CatalogBook { Key = "hc:9", Title = "Not trending" },
            });
            ordered.Should().HaveCount(2);
            ordered[0].Title.Should().Be("Three");
            ordered[1].Title.Should().Be("One");
        }

        [Fact]
        public void SearchHits_ReadTypesenseDocuments_AsObjectOrString()
        {
            const string body = """
                {"data":{"search":{"results":{"found":2,"hits":[
                  {"document":{"id":"382700","title":"Project Hail Mary","author_names":["Andy Weir"],"release_year":2021,"release_date":"2021-05-04","rating":4.48,"ratings_count":21345,"users_count":61234,"has_audiobook":true,"image":{"url":"https://img/phm.jpg"},"description":"Grace.","genres":["Science Fiction","Fiction","Adventure","Space"],"slug":"project-hail-mary"}},
                  {"document":{"id":5,"title":"Year only","release_year":2019}},
                  {"document":{"title":"no id"}}
                ]}}}}
                """;

            var hits = HardcoverBookParser.SearchHits(body)!;

            hits.Should().HaveCount(2);
            hits[0].Key.Should().Be("hc:382700");
            hits[0].Author.Should().Be("Andy Weir");
            hits[0].CoverUrl.Should().Be("https://img/phm.jpg");
            hits[0].HasAudiobook.Should().BeTrue();
            hits[0].Genres.Should().HaveCount(3);
            hits[0].Readers.Should().Be(61234);
            hits[0].Url.Should().Be("https://hardcover.app/books/project-hail-mary");
            hits[1].Year.Should().Be(2019, "release_year fills in when there is no release_date");
            hits[1].HasAudiobook.Should().BeNull();

            var asString = """{"data":{"search":{"results":"{\"hits\":[{\"document\":{\"id\":1,\"title\":\"Dune\"}}]}"}}}""";
            HardcoverBookParser.SearchHits(asString).Should().ContainSingle(b => b.Title == "Dune");
            HardcoverBookParser.SearchHits("""{"data":{"search":{"results":{"found":0}}}}""").Should().BeEmpty();
            HardcoverBookParser.SearchHits("""{"data":{"search":{"results":[]}}}""").Should().BeNull("not an object");
            HardcoverBookParser.SearchHits("""{"errors":[{"message":"nope"}]}""").Should().BeNull();
        }

        [Fact]
        public void AuthorIds_ReadNumericStringIds_EmptyForNoAuthor_NullForNoResults()
        {
            HardcoverBookParser.AuthorIds("""{"data":{"search":{"results":{"hits":[{"document":{"id":"771","name":"Andy Weir"}},{"document":{"id":2}},{"document":{"id":"x"}}]}}}}""").Should().Equal(771, 2);
            HardcoverBookParser.AuthorIds("""{"data":{"search":{"results":{"hits":[]}}}}""").Should().BeEmpty();
            HardcoverBookParser.AuthorIds("""{"data":{}}""").Should().BeNull();
        }

        [Fact]
        public void HardcoverJson_Helpers_ReadLooseShapes()
        {
            using var doc = JsonDocument.Parse("""{"obj":{"url":"https://x"},"str":"{\"a\":1}","bad":"{","num":3,"flag":true,"nul":null,"img":{}}""");
            var e = doc.RootElement;

            HardcoverJson.Obj(e, "obj")!.Value.GetProperty("url").GetString().Should().Be("https://x");
            HardcoverJson.Obj(e, "str")!.Value.GetProperty("a").GetInt32().Should().Be(1);
            HardcoverJson.Obj(e, "bad").Should().BeNull();
            HardcoverJson.Obj(e, "num").Should().BeNull();
            HardcoverJson.Obj(e, "missing").Should().BeNull();
            HardcoverJson.Image(e, "img").Should().BeNull("an image object without a url");
            HardcoverJson.Image(e, "num").Should().BeNull();
            HardcoverJson.Bool(e, "flag").Should().BeTrue();
            HardcoverJson.Bool(e, "num").Should().BeNull();
            HardcoverJson.Present(e, "nul").Should().BeFalse();
            HardcoverJson.Present(e, "num").Should().BeTrue();
            HardcoverJson.Count(e, "num").Should().Be(3);
            HardcoverJson.Count(e, "flag").Should().BeNull();
            HardcoverJson.Id(e, "num").Should().Be(3);
            HardcoverJson.Id(e, "bad").Should().BeNull();
            HardcoverJson.Id(e, "flag").Should().BeNull();
            HardcoverJson.Id(e, "missing").Should().BeNull();
            HardcoverJson.Genres(e).Should().BeEmpty();
        }
    }
}
