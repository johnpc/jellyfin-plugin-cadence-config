using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Deezer;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class DeezerCatalogClientTests
    {
        private sealed class StubHandler : HttpMessageHandler
        {
            private readonly IReadOnlyDictionary<string, string> _byUrl;

            public StubHandler(IReadOnlyDictionary<string, string> byUrl) => _byUrl = byUrl;

            public List<string> Requested { get; } = new();

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                var url = request.RequestUri!.AbsoluteUri;
                Requested.Add(url);
                if (_byUrl.TryGetValue(url, out var body))
                {
                    return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                    {
                        Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json"),
                    });
                }

                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError));
            }
        }

        private static (DeezerCatalogClient Client, StubHandler Handler) ClientFor(IReadOnlyDictionary<string, string> byUrl)
        {
            var handler = new StubHandler(byUrl);
            var factory = Substitute.For<IHttpClientFactory>();
            factory.CreateClient(Arg.Any<string>()).Returns(_ => new HttpClient(handler));
            var playlists = new DeezerClient(factory, NullLogger<DeezerClient>.Instance);
            return (new DeezerCatalogClient(factory, playlists, NullLogger<DeezerCatalogClient>.Instance), handler);
        }

        [Fact]
        public async Task SearchPlaylists_EscapesTheQuery_AndModelsOnlyTheShelfFields()
        {
            var (client, handler) = ClientFor(new Dictionary<string, string>
            {
                ["https://api.deezer.com/search/playlist?q=road%20trip&limit=25"] =
                    "{\"data\":[{\"id\":1282495565,\"title\":\"Road Trip\",\"picture_medium\":\"https://p/250.jpg\",\"nb_tracks\":42,\"user\":{\"name\":\"Deezer Rock Editor\"},\"checksum\":\"x\"}],\"total\":1}",
            });

            var hits = await client.SearchPlaylistsAsync("road trip", CancellationToken.None);

            hits.Should().ContainSingle();
            hits[0].Id.Should().Be(1282495565);
            hits[0].Title.Should().Be("Road Trip");
            hits[0].PictureMedium.Should().Be("https://p/250.jpg");
            hits[0].NbTracks.Should().Be(42);
            hits[0].User!.Name.Should().Be("Deezer Rock Editor");
            handler.Requested.Should().ContainSingle();
        }

        [Fact]
        public async Task Playlist_ById_ReadsTheShelfFields_AndNullsAnErrorEnvelope()
        {
            var (client, _) = ClientFor(new Dictionary<string, string>
            {
                ["https://api.deezer.com/playlist/1282495565"] =
                    "{\"id\":1282495565,\"title\":\"Radar Weekly\",\"picture_medium\":\"https://p/250.jpg\",\"nb_tracks\":85,\"user\":{\"name\":\"Deezer Editors\"},\"tracks\":{\"data\":[]}}",
                ["https://api.deezer.com/playlist/42"] = "{\"error\":{\"type\":\"DataException\",\"message\":\"no data\",\"code\":800}}",
            });

            var found = await client.PlaylistAsync(1282495565, CancellationToken.None);
            found!.Title.Should().Be("Radar Weekly");
            found.NbTracks.Should().Be(85);
            found.User!.Name.Should().Be("Deezer Editors");
            (await client.PlaylistAsync(42, CancellationToken.None)).Should().BeNull();
            (await client.PlaylistAsync(7, CancellationToken.None)).Should().BeNull("unknown url → request fails → null");
        }

        [Fact]
        public async Task ChartPlaylists_AndEditorial_HitTheirEndpoints()
        {
            var (client, _) = ClientFor(new Dictionary<string, string>
            {
                ["https://api.deezer.com/chart/0/playlists?limit=10"] = "{\"data\":[{\"id\":1,\"title\":\"Top\"}]}",
                ["https://api.deezer.com/editorial/0/charts"] =
                    "{\"tracks\":{\"data\":[]},\"albums\":{\"data\":[]},\"playlists\":{\"data\":[{\"id\":2,\"title\":\"Editors\"}]}}",
            });

            (await client.ChartPlaylistsAsync(CancellationToken.None)).Should().ContainSingle(p => p.Title == "Top");
            (await client.EditorialPlaylistsAsync(CancellationToken.None)).Should().ContainSingle(p => p.Title == "Editors");
        }

        [Fact]
        public async Task ChartArtistsAndAlbums_ModelTheDecorationFields()
        {
            var (client, _) = ClientFor(new Dictionary<string, string>
            {
                ["https://api.deezer.com/chart/0/artists?limit=20"] =
                    "{\"data\":[{\"id\":27,\"name\":\"Daft Punk\",\"picture_medium\":\"https://p/dp.jpg\",\"position\":1}]}",
                ["https://api.deezer.com/chart/0/albums?limit=20"] =
                    "{\"data\":[{\"id\":302127,\"title\":\"Discovery\",\"cover_medium\":\"https://c/d.jpg\",\"release_date\":\"2001-03-07\",\"record_type\":\"album\",\"artist\":{\"id\":27,\"name\":\"Daft Punk\"}}]}",
            });

            var artists = await client.ChartArtistsAsync(CancellationToken.None);
            artists.Should().ContainSingle();
            artists[0].Name.Should().Be("Daft Punk");
            artists[0].PictureMedium.Should().Be("https://p/dp.jpg");

            var albums = await client.ChartAlbumsAsync(CancellationToken.None);
            albums.Should().ContainSingle();
            albums[0].Title.Should().Be("Discovery");
            albums[0].ReleaseDate.Should().Be("2001-03-07");
            albums[0].RecordType.Should().Be("album");
            albums[0].Artist!.Name.Should().Be("Daft Punk");
        }

        [Fact]
        public async Task SearchArtist_ReturnsTheFirstHit_OrNull()
        {
            var (client, _) = ClientFor(new Dictionary<string, string>
            {
                ["https://api.deezer.com/search/artist?q=Beyonc%C3%A9&limit=1"] = "{\"data\":[{\"id\":145,\"name\":\"Beyoncé\"}],\"total\":1}",
                ["https://api.deezer.com/search/artist?q=nobody&limit=1"] = "{\"data\":[],\"total\":0}",
            });

            (await client.SearchArtistAsync("Beyoncé", CancellationToken.None))!.Id.Should().Be(145);
            (await client.SearchArtistAsync("nobody", CancellationToken.None)).Should().BeNull();
        }

        [Fact]
        public async Task ArtistAlbums_HitsTheDiscography()
        {
            var (client, _) = ClientFor(new Dictionary<string, string>
            {
                ["https://api.deezer.com/artist/145/albums?limit=10"] =
                    "{\"data\":[{\"id\":9,\"title\":\"Cowboy Carter\",\"release_date\":\"2024-03-29\",\"record_type\":\"album\"}]}",
            });

            var albums = await client.ArtistAlbumsAsync(145, CancellationToken.None);
            albums.Should().ContainSingle(a => a.Title == "Cowboy Carter");
            albums[0].Artist.Should().BeNull("a discography entry carries no artist");
        }

        [Fact]
        public async Task PlaylistTracks_DelegatesToThePagedReader_NullWhenUnreadable()
        {
            var (client, _) = ClientFor(new Dictionary<string, string>
            {
                ["https://api.deezer.com/playlist/42"] = "{\"title\":\"T\",\"nb_tracks\":1,\"tracks\":{\"data\":[{\"title\":\"A\",\"artist\":{\"name\":\"X\"}}]}}",
                ["https://api.deezer.com/playlist/99"] = "{\"error\":{\"type\":\"DataException\",\"message\":\"no data\"}}",
            });

            (await client.PlaylistTracksAsync("42", CancellationToken.None)).Should().ContainSingle(t => t.Title == "A");
            (await client.PlaylistTracksAsync("99", CancellationToken.None)).Should().BeNull();
            (await client.PlaylistTracksAsync("not-an-id", CancellationToken.None)).Should().BeNull();
        }

        [Fact]
        public async Task EveryFailure_IsEmpty_NeverThrows()
        {
            // HTTP 500, Deezer's HTTP-200 error envelope, malformed JSON: all empty.
            var (client, _) = ClientFor(new Dictionary<string, string>
            {
                ["https://api.deezer.com/chart/0/albums?limit=20"] = "{\"error\":{\"type\":\"Exception\",\"message\":\"Quota limit exceeded\"}}",
                ["https://api.deezer.com/editorial/0/charts"] = "{\"error\":{\"type\":\"Exception\",\"message\":\"Quota limit exceeded\"}}",
                ["https://api.deezer.com/search/playlist?q=x&limit=25"] = "<html>not json</html>",
            });

            (await client.ChartArtistsAsync(CancellationToken.None)).Should().BeEmpty("HTTP 500");
            (await client.ChartAlbumsAsync(CancellationToken.None)).Should().BeEmpty("error envelope");
            (await client.EditorialPlaylistsAsync(CancellationToken.None)).Should().BeEmpty("error envelope");
            (await client.SearchPlaylistsAsync("x", CancellationToken.None)).Should().BeEmpty("bad JSON");
            (await client.SearchArtistAsync("x", CancellationToken.None)).Should().BeNull();
        }
    }
}
