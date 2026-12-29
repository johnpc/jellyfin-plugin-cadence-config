using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.BooksDiscover;
using Jellyfin.Plugin.CadenceConfig.Discover;
using Jellyfin.Plugin.CadenceConfig.Metrics;
using NSubstitute;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class BooksDiscoverServiceTests
    {
        private static readonly CancellationToken Ct = CancellationToken.None;

        private readonly IBookCatalog _catalog = Substitute.For<IBookCatalog>();
        private readonly IBookGrabClient _bookGrab = Substitute.For<IBookGrabClient>();
        private readonly IAudiobookLibrary _library = Substitute.For<IAudiobookLibrary>();
        private readonly RecentGrabs _grabs;
        private readonly MetricsRegistry _metrics = new(CadenceMetrics.All);
        private DateTimeOffset _clock = DateTimeOffset.Parse("2026-12-29T12:00:00Z", System.Globalization.CultureInfo.InvariantCulture);

        public BooksDiscoverServiceTests()
        {
            _grabs = new RecentGrabs(() => _clock);
            _catalog.TrendingAsync(Ct).Returns((IReadOnlyList<CatalogBook>?)null);
            _catalog.PopularNewAsync(Ct).Returns((IReadOnlyList<CatalogBook>?)null);
            _catalog.SearchAsync(Arg.Any<string>(), Ct).Returns((IReadOnlyList<CatalogBook>?)null);
            _catalog.ByAuthorAsync(Arg.Any<string>(), Ct).Returns((IReadOnlyList<CatalogBook>?)null);
            _catalog.GetAsync(Arg.Any<string>(), Ct).Returns((CatalogBook?)null);
            _bookGrab.IsConfigured.Returns(true);
            _library.Snapshot().Returns(new AudiobookSnapshot(new[] { new AudiobookEntry("phm", "Project Hail Mary", null, "Andy Weir", null) }));
        }

        private readonly List<TimeSpan> _delays = new();

        private BooksDiscoverService Service() => new(
            _catalog, _bookGrab, _library, _grabs, () => _clock, _metrics, (d, _) =>
            {
                _delays.Add(d);
                return Task.CompletedTask;
            });

        private static CatalogBook Book(string key, string title, string? author, int? year = null) => new() { Key = key, Title = title, Author = author, Year = year };

        [Fact]
        public async Task Trending_PopularNew_DecorateAgainstTheLibrary()
        {
            _catalog.TrendingAsync(Ct).Returns(new[] { Book("hc:1", "Project Hail Mary", "Andy Weir"), Book("hc:2", "The Martian", "Andy Weir") });
            _catalog.PopularNewAsync(Ct).Returns(new[] { Book("hc:3", "New Thing", "Someone") });

            var trending = await Service().TrendingAsync(Ct);
            trending.Books.Select(b => b.Availability).Should().Equal(Availability.OnCadence, Availability.NotOnCadence);
            trending.Books[0].JellyfinItemId.Should().Be("phm");

            (await Service().PopularNewAsync(Ct)).Books.Should().ContainSingle(b => b.Key == "hc:3");
        }

        [Fact]
        public async Task CatalogDown_SectionsAreEmpty()
        {
            (await Service().TrendingAsync(Ct)).Books.Should().BeEmpty();
            (await Service().PopularNewAsync(Ct)).Books.Should().BeEmpty();
            (await Service().SearchAsync("x", Ct)).Books.Should().BeEmpty();
            (await Service().BookAsync("hc:1", Ct)).Should().BeNull();
        }

        [Fact]
        public async Task Search_Trims_AndAsksNothingForABlankQuery()
        {
            _catalog.SearchAsync("hail mary", Ct).Returns(new[] { Book("hc:1", "Project Hail Mary", "Andy Weir") });

            (await Service().SearchAsync("  hail mary ", Ct)).Books.Should().ContainSingle();
            (await Service().SearchAsync("  ", Ct)).Books.Should().BeEmpty();
            (await Service().SearchAsync(null, Ct)).Books.Should().BeEmpty();
            await _catalog.Received(1).SearchAsync(Arg.Any<string>(), Ct);
        }

        [Fact]
        public async Task NewReleases_ScansLibraryAuthorsAlphabetically_KeepsThisYearAndLast_SortsNewestFirst()
        {
            _library.Snapshot().Returns(new AudiobookSnapshot(new[]
            {
                new AudiobookEntry("1", "Project Hail Mary", null, "Andy Weir", null),
                new AudiobookEntry("2", "Dune", null, "Frank Herbert", null),
                new AudiobookEntry("3", "Dune Messiah", null, "Frank Herbert", null),
            }));
            _catalog.ByAuthorAsync("Andy Weir", Ct).Returns(new[]
            {
                Book("hc:10", "Ghostbloods 3", "Andy Weir", 2030),
                Book("hc:11", "Project Hail Mary", "Andy Weir", 2021),
                Book("hc:12", "Brand New", "Andy Weir", 2026),
            });
            _catalog.ByAuthorAsync("Frank Herbert", Ct).Returns(new[]
            {
                Book("hc:20", "Last Year's", "Frank Herbert", 2025),
                Book("hc:21", "Undated", "Frank Herbert"),
            });

            var service = Service();
            (await service.RefreshNewReleasesAsync(null, Ct)).Should().BeTrue();
            var result = await service.NewReleasesAsync(Ct);

            result.Authors.Should().Be(2);
            result.Books.Select(b => b.Title).Should().Equal("Brand New", "Last Year's");
            result.Books[0].Availability.Should().Be(Availability.NotOnCadence);
            Received.InOrder(async () =>
            {
                await _catalog.ByAuthorAsync("Andy Weir", Ct);
                await _catalog.ByAuthorAsync("Frank Herbert", Ct);
            });
        }

        [Fact]
        public async Task Refresh_IsPaced_WaitsOutARefusal_StopsAfterThreeFailuresInARow_KeepsThePartialShelf()
        {
            _library.Snapshot().Returns(new AudiobookSnapshot(new[]
            {
                new AudiobookEntry("a", "A", null, "Aa Author", null),
                new AudiobookEntry("b", "B", null, "Bb Author", null),
                new AudiobookEntry("c", "C", null, "Cc Author", null),
                new AudiobookEntry("d", "D", null, "Dd Author", null),
                new AudiobookEntry("e", "E", null, "Ee Author", null),
            }));
            _catalog.ByAuthorAsync("Aa Author", Ct).Returns(new[] { new CatalogBook { Key = "hc:1", Title = "One", Year = 2026, HasAudiobook = true } });
            // Bb, Cc, Dd fail (rate-limited) → the refresh stops before Ee is ever asked.
            var service = Service();

            (await service.RefreshNewReleasesAsync(null, Ct)).Should().BeTrue();
            var result = await service.NewReleasesAsync(Ct);

            result.Authors.Should().Be(1, "only the authors actually read count");
            result.Complete.Should().BeFalse();
            result.Scanning.Should().BeFalse();
            result.Books.Should().ContainSingle(b => b.Title == "One");
            await _catalog.DidNotReceive().ByAuthorAsync("Ee Author", Ct);
            _delays.Should().Equal(
                NewReleasesScan.Pace, RateLimitPause.Hold,
                NewReleasesScan.Pace, RateLimitPause.Hold,
                NewReleasesScan.Pace);
        }

        [Fact]
        public async Task NewReleases_ServesTheLastRefresh_DecorationIsLive_RequestsNeverScan()
        {
            _catalog.ByAuthorAsync("Andy Weir", Ct).Returns(new[] { Book("hc:12", "Brand New", "Andy Weir", 2026) });
            var service = Service();

            await service.RefreshNewReleasesAsync(null, Ct);
            var first = await service.NewReleasesAsync(Ct);
            first.Books[0].Availability.Should().Be(Availability.NotOnCadence);
            first.Complete.Should().BeTrue();
            first.RefreshedAt.Should().Be(_clock);

            _grabs.Record("Brand New", "Andy Weir");
            _clock = _clock.AddHours(7);
            var second = await service.NewReleasesAsync(Ct);
            second.Books[0].Availability.Should().Be(Availability.BeingAdded, "availability is recomputed on every call");
            await _catalog.Received(1).ByAuthorAsync("Andy Weir", Ct);
        }

        [Fact]
        public async Task Refresh_RunsOnce_ASecondCallerIsToldNo()
        {
            var gate = new TaskCompletionSource<IReadOnlyList<CatalogBook>?>();
            _catalog.ByAuthorAsync("Andy Weir", Ct).Returns(gate.Task);
            var service = Service();

            var running = service.RefreshNewReleasesAsync(null, Ct);
            (await service.RefreshNewReleasesAsync(null, Ct)).Should().BeFalse("one refresh at a time");
            (await service.NewReleasesAsync(Ct)).Scanning.Should().BeTrue();

            gate.SetResult(Array.Empty<CatalogBook>());
            (await running).Should().BeTrue();
            (await service.NewReleasesAsync(Ct)).Scanning.Should().BeFalse();
        }

        [Fact]
        public async Task NewReleases_EmptyLibrary_ReportsZeroAuthors_AsksNothing()
        {
            _library.Snapshot().Returns(AudiobookSnapshot.Empty);
            var service = Service();

            await service.RefreshNewReleasesAsync(null, Ct);
            var result = await service.NewReleasesAsync(Ct);

            result.Authors.Should().Be(0);
            result.Complete.Should().BeTrue();
            result.Books.Should().BeEmpty();
            await _catalog.DidNotReceive().ByAuthorAsync(Arg.Any<string>(), Ct);
        }

        [Fact]
        public async Task Book_DecoratesTheDetail()
        {
            var book = Book("hc:1", "Project Hail Mary", "Andy Weir", 2021);
            book.Description = "Grace.";
            _catalog.GetAsync("hc:1", Ct).Returns(book);

            var detail = (await Service().BookAsync("hc:1", Ct))!;

            detail.Description.Should().Be("Grace.");
            detail.Availability.Should().Be(Availability.OnCadence);
        }

        [Fact]
        public async Task Status_NotConfigured_ElseMapped()
        {
            _bookGrab.IsConfigured.Returns(false);
            (await Service().StatusAsync(Ct)).State.Should().Be(BookGrabState.NotConfigured);
            await _bookGrab.DidNotReceive().StatusAsync(Ct);

            _bookGrab.IsConfigured.Returns(true);
            _bookGrab.StatusAsync(Ct).Returns((BookGrabStatusResponse?)null);
            (await Service().StatusAsync(Ct)).State.Should().Be(BookGrabState.Unreachable);

            _bookGrab.StatusAsync(Ct).Returns(new BookGrabStatusResponse { Ok = true, MamTokenConfigured = true, TransmissionConfigured = true });
            (await Service().StatusAsync(Ct)).State.Should().Be(BookGrabState.Ready);
        }

        [Fact]
        public async Task Editions_NullWithoutBookGrab_ElseSearchesTitleAndAuthor()
        {
            _bookGrab.IsConfigured.Returns(false);
            (await Service().EditionsAsync("Dune", "Frank Herbert", Ct)).Should().BeNull();

            _bookGrab.IsConfigured.Returns(true);
            _bookGrab.SearchAsync("Dune Frank Herbert", Ct).Returns(BookGrabSearchResult.Ok(new[] { new BookGrabBook { Id = "1", Format = "m4b", DownloadUrl = "l", Source = "usenet" } }));
            _bookGrab.SearchAsync("Dune", Ct).Returns(BookGrabSearchResult.Rejected(new BookGrabError { Code = "MAM_AUTH", Error = "expired", Hint = "log in" }));

            (await Service().EditionsAsync(" Dune ", " Frank Herbert ", Ct))!.Editions.Should().ContainSingle();
            var failed = (await Service().EditionsAsync("Dune", " ", Ct))!;
            failed.Editions.Should().BeEmpty();
            failed.Error.Should().Be("BookGrab's MyAnonamouse session isn't valid — log in — expired");
        }

        [Fact]
        public async Task Grab_RecordsOnlyOnSuccess()
        {
            var request = new BookGrabRequest { TorrentLink = "l", Title = "The Martian", Author = "Andy Weir" };
            _bookGrab.GrabAsync(Arg.Is<GrabOrder>(o => o.DownloadUrl == "l"), Ct).Returns(BookGrabGrabResult.Rejected(new BookGrabError { Code = "TRANSMISSION_UPSTREAM", Error = "Transmission refused" }));

            var failed = await Service().GrabAsync(request, Ct);
            failed.Status.Should().Be(GrabStatus.Failed);
            failed.Failure!.Code.Should().Be("TRANSMISSION_UPSTREAM");
            failed.Failure.Error.Should().Be("The download client (Transmission) couldn't take it — Transmission refused");
            _grabs.Contains("The Martian", "Andy Weir").Should().BeFalse("a failed grab is not being added");

            _bookGrab.GrabAsync(Arg.Is<GrabOrder>(o => o.DownloadUrl == "l"), Ct).Returns(BookGrabGrabResult.Unreachable());
            (await Service().GrabAsync(request, Ct)).Failure!.Code.Should().Be("UNREACHABLE");
            _grabs.Contains("The Martian", "Andy Weir").Should().BeFalse();

            _bookGrab.GrabAsync(Arg.Is<GrabOrder>(o => o.DownloadUrl == "l"), Ct).Returns(BookGrabGrabResult.Ok(duplicate: false, "Added to Transmission"));
            var queued = await Service().GrabAsync(request, Ct);
            queued.Status.Should().Be(GrabStatus.Queued);
            queued.Result!.Message.Should().Be("Added to Transmission");
            _grabs.Contains("The Martian", "Andy Weir").Should().BeTrue();

            var text = _metrics.Render();
            text.Should().Contain("cadence_book_grabs_total{source=\"usenet\",outcome=\"failed\"} 2", "a plain link is a Usenet grab; both refusals count")
                .And.Contain("cadence_book_grabs_total{source=\"usenet\",outcome=\"queued\"} 1");
        }

        [Fact]
        public async Task TakingTheLibrarySnapshot_ReportsItsSize()
        {
            _catalog.TrendingAsync(Ct).Returns(new[] { Book("hc:1", "Project Hail Mary", "Andy Weir") });

            await Service().TrendingAsync(Ct);

            _metrics.Render().Should().Contain("cadence_books_in_library 1\n");
        }

        [Fact]
        public async Task Grab_NotConfigured()
        {
            _bookGrab.IsConfigured.Returns(false);

            var outcome = await Service().GrabAsync(new BookGrabRequest { TorrentLink = "l", Title = "T" }, Ct);

            outcome.Status.Should().Be(GrabStatus.NotConfigured);
            outcome.Result.Should().BeNull();
            outcome.Failure.Should().BeNull();
            await _bookGrab.DidNotReceive().GrabAsync(Arg.Any<GrabOrder>(), Ct);
        }
    }
}
