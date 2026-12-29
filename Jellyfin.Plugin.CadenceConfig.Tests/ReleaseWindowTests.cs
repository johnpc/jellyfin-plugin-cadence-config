using System;
using System.Linq;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Deezer;
using Jellyfin.Plugin.CadenceConfig.Discover;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class ReleaseWindowTests
    {
        private static readonly DateOnly Today = new(2026, 12, 29);

        private static DeezerCatalogAlbum Album(string title, string? date, string? kind = "album") =>
            new() { Title = title, ReleaseDate = date, RecordType = kind };

        [Fact]
        public void Recent_KeepsTheLast90Days_NotTheFuture_SortedNewestFirst()
        {
            var albums = new[]
            {
                Album("old", "2026-09-29"),        // 91 days ago
                Album("edge", "2026-09-30"),       // exactly 90 days ago
                Album("mid", "2026-11-15"),
                Album("today", "2026-12-29"),
                Album("tomorrow", "2026-12-30"),
                Album("undated", null),
                Album("placeholder", "0000-00-00"),
            };

            ReleaseWindow.Recent(albums, Today).Select(a => a.Title).Should().Equal("today", "mid", "edge");
        }

        [Theory]
        [InlineData("album", true)]
        [InlineData("EP", true)]
        [InlineData("single", true)]
        [InlineData("compilation", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        public void Recent_KeepsAlbumsEpsAndSinglesOnly(string? kind, bool kept)
        {
            ReleaseWindow.Recent(new[] { Album("x", "2026-12-01", kind) }, Today).Should().HaveCount(kept ? 1 : 0);
        }

        [Fact]
        public void NewestFirst_SortsDecoratedAlbums_UndatedLast()
        {
            var sorted = ReleaseWindow.NewestFirst(new[]
            {
                new DiscoverAlbum { Title = "b", ReleaseDate = "2026-11-01" },
                new DiscoverAlbum { Title = "none", ReleaseDate = null },
                new DiscoverAlbum { Title = "a", ReleaseDate = "2026-12-01" },
            });

            sorted.Select(a => a.Title).Should().Equal("a", "b", "none");
        }

        [Theory]
        [InlineData("2026-12-29", "2026-12-29")]
        [InlineData("0000-00-00", null)]
        [InlineData("2026-12", null)]
        [InlineData("", null)]
        [InlineData(null, null)]
        public void Normalize_AcceptsDeezerDatesOnly(string? raw, string? expected)
        {
            ReleaseWindow.Normalize(raw).Should().Be(expected);
        }
    }
}
