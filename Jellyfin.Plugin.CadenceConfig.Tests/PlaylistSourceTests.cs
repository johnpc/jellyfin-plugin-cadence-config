using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.AppleMusic;
using Jellyfin.Plugin.CadenceConfig.Deezer;
using Jellyfin.Plugin.CadenceConfig.Sync;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class PlaylistSourceTests
    {
        private const string PlaylistPath = "/v1/catalog/us/playlists/pl.abc?include[songs]=artists";
        private const string NextPath = "/v1/catalog/us/playlists/pl.abc/tracks?offset=1";
        private const string SecondPage = NextPath + "&include=artists";

        private static PlaylistSource Source(AppleMusicFixture web)
        {
            var factory = Substitute.For<IHttpClientFactory>();
            factory.CreateClient(Arg.Any<string>()).Returns(_ => new HttpClient(web, disposeHandler: false));
            return new PlaylistSource(
                new DeezerClient(factory, NullLogger<DeezerClient>.Instance),
                new AppleMusicPlaylistClient(web.Api()));
        }

        private static AppleMusicFixture TwoPages()
        {
            var web = new AppleMusicFixture();
            web.Bodies[PlaylistPath] = $@"{{""data"":[{{""id"":""pl.abc"",""attributes"":{{""name"":""Today's Hits""}},
                ""relationships"":{{""tracks"":{{""next"":""{NextPath}"",""data"":[
                {{""id"":""1615585008"",""attributes"":{{""name"":""As It Was"",""artistName"":""Harry Styles"",""albumName"":""Harry's House""}}}}]}}}}}}]}}";
            web.Bodies[SecondPage] = @"{""data"":[{""id"":""i.unnumbered"",""attributes"":{""name"":""Why Not?"",""artistName"":""Offset, Quavo & Loe Shimmy""},
                ""relationships"":{""artists"":{""data"":[{""attributes"":{""name"":""Offset""}},{""attributes"":{""name"":""Quavo""}}]}}}]}";
            return web;
        }

        [Theory]
        [InlineData("https://music.apple.com/us/playlist/todays-hits/pl.f4d106fed2bd41149aaacabb233eb5eb", "pl.f4d106fed2bd41149aaacabb233eb5eb")]
        [InlineData("music.apple.com/gb/playlist/mine/pl.u-AbC123xyz?ls=1", "pl.u-AbC123xyz")]
        [InlineData(" pl.u-AbC123xyz ", "pl.u-AbC123xyz")]
        [InlineData("https://www.deezer.com/en/playlist/908622995?utm=x", "908622995")]
        [InlineData("908622995", "908622995")]
        [InlineData("https://example.com/playlist/pl.abc", null)]
        [InlineData("https://music.apple.com/us/album/x/1615584999", null)]
        [InlineData("pl.abc/../../me", null)]
        [InlineData("", null)]
        [InlineData(null, null)]
        public void ParseId_RecognizesBothServices(string? input, string? expected)
        {
            PlaylistSource.ParseId(input).Should().Be(expected);
        }

        [Fact]
        public async Task AppleMusicPlaylist_IsReadThroughEveryPage()
        {
            var playlist = await Source(TwoPages()).FetchPlaylistAsync("pl.abc", CancellationToken.None);

            playlist!.Title.Should().Be("Today's Hits");
            playlist.Tracks.Select(t => (t.Id, t.Title, t.Artist!.Name)).Should().Equal(
                (1615585008L, "As It Was", "Harry Styles"),
                (0L, "Why Not?", "Offset"));
            playlist.Tracks[0].Album!.Title.Should().Be("Harry's House");
        }

        [Fact]
        public async Task AppleMusicPlaylist_IsNullWhenAPageIsMissing()
        {
            var web = TwoPages();
            web.Bodies.Remove(SecondPage);

            (await Source(web).FetchPlaylistAsync("pl.abc", CancellationToken.None))
                .Should().BeNull("half a playlist would make the rest look new on the next sync");
        }

        [Theory]
        [InlineData("{}")]
        [InlineData(@"{""data"":[]}")]
        [InlineData(@"{""data"":[{""id"":""pl.abc""}]}")]
        public async Task AppleMusicPlaylist_IsNullWhenTheResponseHasNoTracks(string body)
        {
            var web = new AppleMusicFixture();
            web.Bodies[PlaylistPath] = body;

            (await Source(web).FetchPlaylistAsync("pl.abc", CancellationToken.None)).Should().BeNull();
        }

        [Fact]
        public async Task AppleMusicPlaylist_IsNullWithoutCredentials()
        {
            var web = TwoPages();
            web.Credentials = web.Credentials with { TeamId = string.Empty };

            (await Source(web).FetchPlaylistAsync("pl.abc", CancellationToken.None)).Should().BeNull();
            web.Requests.Should().BeEmpty();
        }

        [Fact]
        public async Task NumericIds_StillGoToDeezer()
        {
            var web = new AppleMusicFixture();
            web.Bodies["/playlist/42"] = @"{""title"":""Road Trip"",""tracks"":{""data"":[{""title"":""A"",""artist"":{""name"":""X""}}]}}";

            var playlist = await Source(web).FetchPlaylistAsync("42", CancellationToken.None);

            playlist!.Title.Should().Be("Road Trip");
            web.Requests.Should().ContainSingle().Which.RequestUri!.Host.Should().Be("api.deezer.com");
        }
    }
}
