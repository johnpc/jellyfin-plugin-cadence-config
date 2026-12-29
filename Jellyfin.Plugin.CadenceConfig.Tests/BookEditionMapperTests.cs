using System.Linq;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.BooksDiscover;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class BookEditionMapperTests
    {
        [Fact]
        public void Map_M4bFirst_ThenMostSeeded_DroppingLinklessListings()
        {
            var search = BookGrabSearchResult.Ok(new[]
            {
                new BookGrabBook { Id = "mp3-80", Title = "T", Author = "A", Format = "mp3", Seeders = 80, TorrentLink = "l1", Narrator = " ", Length = string.Empty, Size = null },
                new BookGrabBook { Id = "m4b-10", Title = "T", Author = "A", Format = "M4B", Seeders = 10, DownloadUrl = "l2", Source = "usenet", ReleaseTitle = "T.Unabridged", Narrator = "Ray Porter", Length = "16 hrs", Size = "450 MiB" },
                new BookGrabBook { Id = "both-50", Title = "T", Author = "A", Format = "mp3 m4b", Seeders = 50, TorrentLink = "l3" },
                new BookGrabBook { Id = "no-link", Title = "T", Author = "A", Format = "m4b", Seeders = 999, TorrentLink = null },
            });

            var result = BookEditionMapper.Map(search);

            result.Error.Should().BeNull();
            result.Editions.Select(e => e.Id).Should().Equal("both-50", "m4b-10", "mp3-80");
            result.Editions[0].Narrator.Should().BeNull();
            result.Editions[1].Narrator.Should().Be("Ray Porter");
            result.Editions[1].Length.Should().Be("16 hrs");
            result.Editions[1].Size.Should().Be("450 MiB");
            result.Editions[2].Narrator.Should().BeNull("blank reads as unknown");
            result.Editions[2].Length.Should().BeNull();
        }

        [Fact]
        public void Map_Rejected_IsEmptyWithTheSentence()
        {
            var rejected = BookEditionMapper.Map(BookGrabSearchResult.Rejected(new BookGrabError { Code = "MAM_AUTH", Error = "MAM session expired", Hint = "Refresh it" }));

            rejected.Editions.Should().BeEmpty();
            rejected.Error.Should().Be("BookGrab's MyAnonamouse session isn't valid — Refresh it — MAM session expired");
        }

        [Fact]
        public void Map_Unreachable_IsEmptyWithTheSentence()
        {
            var unreachable = BookEditionMapper.Map(BookGrabSearchResult.Unreachable());

            unreachable.Editions.Should().BeEmpty();
            unreachable.Error.Should().Be("BookGrab isn't reachable right now");
        }

        [Fact]
        public void Map_NoListings_IsEmptyWithNoError()
        {
            var none = BookEditionMapper.Map(BookGrabSearchResult.Ok(System.Array.Empty<BookGrabBook>()));

            none.Editions.Should().BeEmpty();
            none.Error.Should().BeNull("nothing found is not a failure");
        }

        [Theory]
        [InlineData("m4b", true)]
        [InlineData("M4B", true)]
        [InlineData("mp3 m4b", true)]
        [InlineData("mp3", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        public void IsM4b(string? format, bool expected)
        {
            BookEditionMapper.IsM4b(format).Should().Be(expected);
        }

        [Fact]
        public void CarriesSourceAndReleaseTitle_AndFallsBackToTorrentLink()
        {
            var result = BookEditionMapper.Map(BookGrabSearchResult.Ok(new[]
            {
                new BookGrabBook { Id = "nzb", Title = "T", Author = "A", Format = "m4b", Seeders = 3, DownloadUrl = "https://prowlarr/dl", Source = "usenet", ReleaseTitle = "T.2024.Unabridged" },
                new BookGrabBook { Id = "old", Title = "T", Author = "A", Format = "mp3", Seeders = 9, TorrentLink = "https://www.myanonamouse.net/tor/download.php/x" },
            }));

            result.Editions.Should().HaveCount(2);
            result.Editions[0].Source.Should().Be("usenet");
            result.Editions[0].ReleaseTitle.Should().Be("T.2024.Unabridged");
            result.Editions[0].TorrentLink.Should().Be("https://prowlarr/dl", "the download link rides in the field the shipped client reads");
            result.Editions[1].Source.Should().Be("mam", "a pre-Usenet listing without a source is MAM");
            result.Editions[1].ReleaseTitle.Should().BeNull();
        }
    }
}
