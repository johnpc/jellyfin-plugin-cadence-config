using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Deezer;
using Jellyfin.Plugin.CadenceConfig.Discover;
using Jellyfin.Plugin.CadenceConfig.Lidarr;
using Jellyfin.Plugin.CadenceConfig.Metrics;
using NSubstitute;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class DiscoverServiceTests
    {
        private static readonly Guid Caller = Guid.NewGuid();
        private static readonly CancellationToken Ct = CancellationToken.None;

        private readonly IDeezerCatalog _deezer = Substitute.For<IDeezerCatalog>();
        private readonly ILidarrArtists _lidarr = Substitute.For<ILidarrArtists>();
        private readonly IDiscoverLibrary _library = Substitute.For<IDiscoverLibrary>();
        private readonly MetricsRegistry _metrics = new(CadenceMetrics.All);
        private DateTimeOffset _clock = DateTimeOffset.Parse("2026-12-29T12:00:00Z", System.Globalization.CultureInfo.InvariantCulture);

        public DiscoverServiceTests()
        {
            _deezer.ChartPlaylistsAsync(Ct).Returns(Array.Empty<DeezerCatalogPlaylist>());
            _deezer.EditorialPlaylistsAsync(Ct).Returns(Array.Empty<DeezerCatalogPlaylist>());
            _deezer.SearchPlaylistsAsync(Arg.Any<string>(), Ct).Returns(Array.Empty<DeezerCatalogPlaylist>());
            _deezer.ChartArtistsAsync(Ct).Returns(Array.Empty<DeezerCatalogArtist>());
            _deezer.ChartAlbumsAsync(Ct).Returns(Array.Empty<DeezerCatalogAlbum>());
            _deezer.ArtistAlbumsAsync(Arg.Any<long>(), Ct).Returns(Array.Empty<DeezerCatalogAlbum>());
            _deezer.SearchArtistAsync(Arg.Any<string>(), Ct).Returns((DeezerCatalogArtist?)null);
            _deezer.PlaylistTracksAsync(Arg.Any<string>(), Ct).Returns((IReadOnlyList<DeezerTrack>?)null);
            _lidarr.TrackedArtistNamesAsync(Ct).Returns((IReadOnlyList<string>?)null);
            _library.Catalog().Returns(CatalogSnapshot.Empty);
            _library.TrackIndex().Returns(new Dictionary<TrackKey, string>());
            _library.FavoriteArtistNames(Arg.Any<Guid>()).Returns(Array.Empty<string>());
            _library.FollowedPlaylistId(Arg.Any<Guid>(), Arg.Any<string>()).Returns((string?)null);
        }

        private DiscoverService Service() => new(_deezer, _lidarr, _library, () => _clock, _metrics);

        [Fact]

        public async Task Playlist_ById_MapsTheCard_MarksFollowing_NullsBadOrUnknownIds()

        {

            _deezer.PlaylistAsync(1282495565, Ct).Returns(new DeezerCatalogPlaylist { Id = 1282495565, Title = "Radar Weekly", NbTracks = 85 });

            _deezer.PlaylistAsync(42, Ct).Returns((DeezerCatalogPlaylist?)null);

            _library.FollowedPlaylistId(Caller, "1282495565").Returns("abcdefabcdefabcdefabcdefabcdefab");


            var card = await Service().PlaylistAsync(Caller, "1282495565", Ct);

            card!.Title.Should().Be("Radar Weekly");

            card.TrackCount.Should().Be(85);

            card.Following.Should().BeTrue();

            card.JellyfinPlaylistId.Should().Be("abcdefabcdefabcdefabcdefabcdefab");


            (await Service().PlaylistAsync(Caller, "42", Ct)).Should().BeNull();

            (await Service().PlaylistAsync(Caller, "not-a-number", Ct)).Should().BeNull();

            (await Service().PlaylistAsync(Caller, "-1", Ct)).Should().BeNull();

            await _deezer.DidNotReceive().PlaylistAsync(-1, Ct);

        }


        [Fact]
        public async Task Playlists_NoQuery_MergesChartAndEditorial_MarksFollowed()
        {
            _deezer.ChartPlaylistsAsync(Ct).Returns(new[] { new DeezerCatalogPlaylist { Id = 1, Title = "Top" }, new DeezerCatalogPlaylist { Id = 2, Title = "Hits" } });
            _deezer.EditorialPlaylistsAsync(Ct).Returns(new[] { new DeezerCatalogPlaylist { Id = 2, Title = "Hits again" }, new DeezerCatalogPlaylist { Id = 3, Title = "Editors" } });
            _library.FollowedPlaylistId(Caller, "2").Returns("0f8fad5b-d9cb-469f-a165-70867728950e");

            var result = await Service().PlaylistsAsync(Caller, "  ", Ct);

            result.Items.Select(p => p.Title).Should().Equal("Top", "Hits", "Editors");
            result.Items[1].Following.Should().BeTrue();
            result.Items[1].JellyfinPlaylistId.Should().Be("0f8fad5bd9cb469fa16570867728950e");
            result.Items[0].Following.Should().BeFalse();
            await _deezer.DidNotReceive().SearchPlaylistsAsync(Arg.Any<string>(), Ct);
        }

        [Fact]
        public async Task Playlists_WithQuery_Searches_TrimmingIt()
        {
            _deezer.SearchPlaylistsAsync("road trip", Ct).Returns(new[] { new DeezerCatalogPlaylist { Id = 9, Title = "Road Trip" } });

            var result = await Service().PlaylistsAsync(Caller, " road trip ", Ct);

            result.Items.Should().ContainSingle(p => p.DeezerId == "9");
            await _deezer.DidNotReceive().ChartPlaylistsAsync(Ct);
        }

        [Fact]
        public async Task Playlists_DeezerDown_IsEmpty()
        {
            (await Service().PlaylistsAsync(Caller, null, Ct)).Items.Should().BeEmpty();
            (await Service().PlaylistsAsync(Caller, "x", Ct)).Items.Should().BeEmpty();
        }

        [Fact]
        public async Task Coverage_MatchesAgainstTheCachedIndex()
        {
            _deezer.PlaylistTracksAsync("42", Ct).Returns(new[]
            {
                new DeezerTrack { Title = "One More Time", Artist = new DeezerArtist { Name = "Daft Punk" } },
                new DeezerTrack { Title = "Halo", Artist = new DeezerArtist { Name = "Beyoncé" } },
            });
            _library.TrackIndex().Returns(new Dictionary<TrackKey, string> { [new TrackKey("Daft Punk", "One More Time")] = "id-omt" });

            var coverage = await Service().CoverageAsync("42", Ct);

            coverage.Total.Should().Be(2);
            coverage.OnCadence.Should().Be(1);
            coverage.MissingArtists.Should().Equal("Beyoncé");
            coverage.Tracks[0].ItemId.Should().Be("id-omt");
        }

        [Fact]
        public async Task Coverage_UnreadablePlaylist_IsUnknown_NotAnError()
        {
            var coverage = await Service().CoverageAsync("99", Ct);

            coverage.DeezerId.Should().Be("99");
            coverage.Total.Should().Be(0);
            coverage.Tracks.Should().BeEmpty();
            _library.DidNotReceive().TrackIndex();
        }

        [Fact]
        public async Task Trending_DecoratesArtistsAndAlbums_WithCatalogAndLidarr()
        {
            _deezer.ChartArtistsAsync(Ct).Returns(new[] { new DeezerCatalogArtist { Id = 1, Name = "Daft Punk" }, new DeezerCatalogArtist { Id = 2, Name = "Beyoncé" }, new DeezerCatalogArtist { Id = 3, Name = "Queen" } });
            _deezer.ChartAlbumsAsync(Ct).Returns(new[] { new DeezerCatalogAlbum { Id = 10, Title = "Discovery", Artist = new DeezerCatalogArtist { Name = "Daft Punk" } } });
            _lidarr.TrackedArtistNamesAsync(Ct).Returns(new[] { "Beyoncé" });
            _library.Catalog().Returns(new CatalogSnapshot(
                new[] { new CatalogArtist("art-dp", "Daft Punk") },
                new[] { new CatalogAlbum("alb", "Discovery", new[] { "Daft Punk" }) }));

            var trending = await Service().TrendingAsync(Ct);

            trending.Artists.Select(a => a.Availability).Should().Equal(Availability.OnCadence, Availability.BeingAdded, Availability.NotOnCadence);
            trending.Artists[0].JellyfinArtistId.Should().Be("art-dp");
            trending.Albums.Should().ContainSingle();
            trending.Albums[0].Availability.Should().Be(Availability.OnCadence);
            trending.Albums[0].JellyfinAlbumId.Should().Be("alb");
            _metrics.Render().Should().Contain("cadence_lidarr_tracked_artists 1\n", "the gauge is set whenever Lidarr answered");
        }

        [Fact]
        public async Task Trending_LeavesTheTrackedArtistGaugeAlone_WhenLidarrDidNotAnswer()
        {
            await Service().TrendingAsync(Ct);

            _metrics.Render().Should().NotContain("\ncadence_lidarr_tracked_artists ", "only the HELP/TYPE lines mention it");
        }

        [Fact]
        public async Task Trending_LidarrUnconfigured_NeverSaysBeingAdded()
        {
            _deezer.ChartArtistsAsync(Ct).Returns(new[] { new DeezerCatalogArtist { Id = 2, Name = "Beyoncé" } });

            var trending = await Service().TrendingAsync(Ct);

            trending.Artists.Should().ContainSingle().Which.Availability.Should().Be(Availability.NotOnCadence);
            trending.Albums.Should().BeEmpty();
        }

        [Fact]
        public async Task NewReleases_ScansFavoritesAlphabetically_KeepsTheWindow_SortsNewestFirst()
        {
            _library.FavoriteArtistNames(Caller).Returns(new[] { "Queen", "Beyoncé", "Unknown Act" });
            _deezer.SearchArtistAsync("Beyoncé", Ct).Returns(new DeezerCatalogArtist { Id = 145, Name = "Beyoncé" });
            _deezer.SearchArtistAsync("Queen", Ct).Returns(new DeezerCatalogArtist { Id = 412, Name = "Queen" });
            _deezer.ArtistAlbumsAsync(145, Ct).Returns(new[]
            {
                new DeezerCatalogAlbum { Id = 1, Title = "Recent Single", ReleaseDate = "2026-11-20", RecordType = "single" },
                new DeezerCatalogAlbum { Id = 2, Title = "Old Album", ReleaseDate = "2024-03-29", RecordType = "album" },
            });
            _deezer.ArtistAlbumsAsync(412, Ct).Returns(new[]
            {
                new DeezerCatalogAlbum { Id = 3, Title = "Newest EP", ReleaseDate = "2026-12-20", RecordType = "ep" },
                new DeezerCatalogAlbum { Id = 4, Title = "Best Of", ReleaseDate = "2026-12-21", RecordType = "compilation" },
            });
            _lidarr.TrackedArtistNamesAsync(Ct).Returns(new[] { "Queen" });

            var result = await Service().NewReleasesAsync(Caller, Ct);

            result.FollowedArtists.Should().Be(3);
            result.Albums.Select(a => a.Title).Should().Equal("Newest EP", "Recent Single");
            result.Albums[0].Artist.Should().Be("Queen");
            result.Albums[0].Availability.Should().Be(Availability.BeingAdded);
            result.Albums[1].Artist.Should().Be("Beyoncé");
            result.Albums[1].Availability.Should().Be(Availability.NotOnCadence);
            await _deezer.DidNotReceive().ArtistAlbumsAsync(0, Ct);
        }

        [Fact]
        public async Task NewReleases_CachedPerCallerForSixHours()
        {
            _library.FavoriteArtistNames(Caller).Returns(new[] { "Queen" });
            _deezer.SearchArtistAsync("Queen", Ct).Returns(new DeezerCatalogArtist { Id = 412, Name = "Queen" });
            var service = Service();

            var first = await service.NewReleasesAsync(Caller, Ct);
            _clock = _clock.AddHours(5);
            (await service.NewReleasesAsync(Caller, Ct)).Should().BeSameAs(first);
            (await service.NewReleasesAsync(Guid.NewGuid(), Ct)).Should().NotBeSameAs(first, "another caller has their own");
            _clock = _clock.AddHours(2);
            (await service.NewReleasesAsync(Caller, Ct)).Should().NotBeSameAs(first);

            await _deezer.Received(2).SearchArtistAsync("Queen", Ct);
        }

        [Fact]
        public async Task NewReleases_NoFavorites_ReportsZero_AsksDeezerNothing()
        {
            var result = await Service().NewReleasesAsync(Caller, Ct);

            result.FollowedArtists.Should().Be(0);
            result.Albums.Should().BeEmpty();
            await _deezer.DidNotReceive().SearchArtistAsync(Arg.Any<string>(), Ct);
        }
    }
}
