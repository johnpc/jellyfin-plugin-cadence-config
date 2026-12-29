using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.BooksDiscover;
using NSubstitute;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class BookCatalogChainTests
    {
        private static readonly CancellationToken Ct = CancellationToken.None;
        private static readonly IReadOnlyList<CatalogBook> FromHardcover = new[] { new CatalogBook { Key = "hc:1", Title = "HC" } };
        private static readonly IReadOnlyList<CatalogBook> FromOpenLibrary = new[] { new CatalogBook { Key = "ol:OL1W", Title = "OL" } };

        private readonly IBookCatalog _hardcover = Substitute.For<IBookCatalog>();
        private readonly IBookCatalog _openLibrary = Substitute.For<IBookCatalog>();
        private bool _configured = true;

        public BookCatalogChainTests()
        {
            _openLibrary.TrendingAsync(Ct).Returns(FromOpenLibrary);
            _openLibrary.SearchAsync(Arg.Any<string>(), Ct).Returns(FromOpenLibrary);
            _openLibrary.ByAuthorAsync(Arg.Any<string>(), Ct).Returns(FromOpenLibrary);
            _openLibrary.PopularNewAsync(Ct).Returns((IReadOnlyList<CatalogBook>?)null);
        }

        private BookCatalogChain Chain() => new(_hardcover, () => _configured, _openLibrary);

        [Fact]
        public async Task HardcoverAnswers_WhenConfigured()
        {
            _hardcover.TrendingAsync(Ct).Returns(FromHardcover);
            _hardcover.PopularNewAsync(Ct).Returns(FromHardcover);
            _hardcover.SearchAsync("q", Ct).Returns(FromHardcover);
            _hardcover.ByAuthorAsync("a", Ct).Returns(FromHardcover);

            (await Chain().TrendingAsync(Ct)).Should().BeSameAs(FromHardcover);
            (await Chain().PopularNewAsync(Ct)).Should().BeSameAs(FromHardcover);
            (await Chain().SearchAsync("q", Ct)).Should().BeSameAs(FromHardcover);
            (await Chain().ByAuthorAsync("a", Ct)).Should().BeSameAs(FromHardcover);
            await _openLibrary.DidNotReceive().TrendingAsync(Ct);
        }

        [Fact]
        public async Task HardcoverEmpty_IsAnAnswer_NotAFallback()
        {
            _hardcover.SearchAsync("q", Ct).Returns(new List<CatalogBook>());

            (await Chain().SearchAsync("q", Ct)).Should().BeEmpty();
            await _openLibrary.DidNotReceive().SearchAsync(Arg.Any<string>(), Ct);
        }

        [Fact]
        public async Task HardcoverFailed_SearchFallsBack_ShelvesDoNot()
        {
            _hardcover.TrendingAsync(Ct).Returns((IReadOnlyList<CatalogBook>?)null);
            _hardcover.PopularNewAsync(Ct).Returns((IReadOnlyList<CatalogBook>?)null);
            _hardcover.ByAuthorAsync(Arg.Any<string>(), Ct).Returns((IReadOnlyList<CatalogBook>?)null);
            _hardcover.SearchAsync(Arg.Any<string>(), Ct).Returns((IReadOnlyList<CatalogBook>?)null);

            (await Chain().SearchAsync("q", Ct)).Should().BeSameAs(FromOpenLibrary, "a typed search deserves any answer");
            (await Chain().TrendingAsync(Ct)).Should().BeNull("an Open Library shelf has no audiobook or language facts");
            (await Chain().PopularNewAsync(Ct)).Should().BeNull();
            (await Chain().ByAuthorAsync("A", Ct)).Should().BeNull();
            await _openLibrary.DidNotReceive().TrendingAsync(Ct);
            await _openLibrary.DidNotReceive().ByAuthorAsync(Arg.Any<string>(), Ct);
        }

        [Fact]
        public async Task NoToken_OpenLibraryOnly_HardcoverNeverAsked()
        {
            _configured = false;

            (await Chain().TrendingAsync(Ct)).Should().BeSameAs(FromOpenLibrary);
            (await Chain().SearchAsync("q", Ct)).Should().BeSameAs(FromOpenLibrary);
            await _hardcover.DidNotReceive().TrendingAsync(Ct);
            await _hardcover.DidNotReceive().SearchAsync(Arg.Any<string>(), Ct);
        }

        [Fact]
        public async Task Get_RoutesByKeyPrefix_WithoutFallback()
        {
            _hardcover.GetAsync("7", Ct).Returns(new CatalogBook { Key = "hc:7" });
            _openLibrary.GetAsync("OL7W", Ct).Returns(new CatalogBook { Key = "ol:OL7W" });

            (await Chain().GetAsync("hc:7", Ct))!.Key.Should().Be("hc:7");
            (await Chain().GetAsync("ol:OL7W", Ct))!.Key.Should().Be("ol:OL7W");
            (await Chain().GetAsync("OL7W", Ct)).Should().BeNull("no prefix");
            (await Chain().GetAsync("hc:", Ct)).Should().BeNull();
            await _hardcover.Received(1).GetAsync(Arg.Any<string>(), Ct);
            await _openLibrary.Received(1).GetAsync(Arg.Any<string>(), Ct);
        }
    }
}
