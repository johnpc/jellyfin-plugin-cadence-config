using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.BooksDiscover;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class OpenLibraryWorkParserTests
    {
        /// <summary>Trimmed from openlibrary.org/search.json?q=project+hail+mary (2026-12-29).</summary>
        private const string Search = """
            {"numFound":3,"docs":[
              {"author_name":["Andy Weir"],"cover_i":10389354,"first_publish_year":2021,"key":"/works/OL20930183W","title":"Project Hail Mary"},
              {"key":"/works/OL2W","title":"No author or cover"},
              {"author_name":["X"],"title":"No key"},
              {"key":"/works/OL3W","author_name":["Y"]}
            ]}
            """;

        [Fact]
        public void ParseList_ReadsSearchDocs_SkippingKeylessAndTitleless()
        {
            var works = OpenLibraryWorkParser.ParseList(Search, "docs");

            works.Should().HaveCount(2);
            works[0].Source.Should().Be(BookSource.OpenLibrary);
            works[0].Key.Should().Be("ol:OL20930183W");
            works[0].Title.Should().Be("Project Hail Mary");
            works[0].Author.Should().Be("Andy Weir");
            works[0].CoverUrl.Should().Be("https://covers.openlibrary.org/b/id/10389354-M.jpg");
            works[0].Year.Should().Be(2021);
            works[0].Url.Should().Be("https://openlibrary.org/works/OL20930183W");
            works[0].Readers.Should().BeNull("Open Library has no reader counts");
            works[1].Author.Should().BeNull();
            works[1].CoverUrl.Should().BeNull();
            works[1].Year.Should().BeNull();
        }

        [Fact]
        public void ParseList_ReadsTheTrendingWorksField_AndToleratesMissingLists()
        {
            OpenLibraryWorkParser.ParseList("""{"query":"trending","works":[{"key":"/works/OL1W","title":"T","cover_i":-1}]}""", "works")
                .Should().ContainSingle(w => w.Key == "ol:OL1W" && w.CoverUrl == null);
            OpenLibraryWorkParser.ParseList("""{"numFound":0}""", "docs").Should().BeEmpty();
            OpenLibraryWorkParser.ParseList("""{"docs":"nope"}""", "docs").Should().BeEmpty();
        }

        [Fact]
        public void ParseWork_ReadsDescriptionAsStringOrObject_AndFirstCover()
        {
            var asString = OpenLibraryWorkParser.ParseWork("""{"key":"/works/OL1W","title":"Dune","description":"  A desert planet. ","covers":[-1,12345]}""", "OL1W")!;
            asString.Description.Should().Be("A desert planet.");
            asString.CoverUrl.Should().Be("https://covers.openlibrary.org/b/id/12345-M.jpg");
            asString.Key.Should().Be("ol:OL1W");
            asString.Author.Should().BeNull("works carry author keys, not names");

            var asObject = OpenLibraryWorkParser.ParseWork("""{"title":"Dune","description":{"type":"/type/text","value":"Spice."}}""", "OL1W")!;
            asObject.Description.Should().Be("Spice.");
            asObject.CoverUrl.Should().BeNull();

            OpenLibraryWorkParser.ParseWork("""{"title":"Dune","description":{"type":"/type/text","value":" "}}""", "OL1W")!.Description.Should().BeNull();
            OpenLibraryWorkParser.ParseWork("""{"title":"Dune","description":42}""", "OL1W")!.Description.Should().BeNull();
            OpenLibraryWorkParser.ParseWork("""{"key":"/works/OL1W"}""", "OL1W").Should().BeNull("no title");
            OpenLibraryWorkParser.ParseWork("""[]""", "OL1W").Should().BeNull();
        }

        [Fact]
        public void StripKey_AndCover()
        {
            OpenLibraryWorkParser.StripKey("/works/OL1W").Should().Be("OL1W");
            OpenLibraryWorkParser.StripKey("OL1W").Should().Be("OL1W");
            OpenLibraryWorkParser.CoverOf(null).Should().BeNull();
            OpenLibraryWorkParser.CoverOf(0).Should().BeNull();
            OpenLibraryWorkParser.CoverOf(7).Should().Be("https://covers.openlibrary.org/b/id/7-M.jpg");
        }
    }
}
