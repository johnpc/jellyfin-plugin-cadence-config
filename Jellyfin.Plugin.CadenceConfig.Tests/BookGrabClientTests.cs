using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.BooksDiscover;
using Jellyfin.Plugin.CadenceConfig.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class BookGrabClientTests
    {
        private const string SearchBody = """
            {"books":[
              {"id":"1","title":"Project Hail Mary","author":"Andy Weir","narrator":"Ray Porter","format":"m4b","length":"16 hrs","downloadUrl":"https://mam/tor/download.php/abc","source":"mam","category":"audiobook","size":"450 MiB","seeders":40,"leechers":1},
              {"id":"2","title":"Project Hail Mary","author":"Andy Weir","format":"mp3","torrentLink":"https://mam/tor/download.php/def","size":null,"seeders":80}
            ],"hasMore":false,"totalResults":2}
            """;

        private static BookGrabClient ClientFor(ScoreHttpFixture http, string url = "http://bg:3333") =>
            new(http.Factory(), () => new PluginConfiguration { BookGrabUrl = url }, NullLogger<BookGrabClient>.Instance);

        [Fact]
        public async Task Search_HitsTheAudiobookSearch_AndReadsCamelCaseBooks()
        {
            var http = new ScoreHttpFixture();
            http.Enqueue(SearchBody);

            var result = await ClientFor(http).SearchAsync("Project Hail Mary Andy Weir", CancellationToken.None);

            result.Status.Should().Be(BookGrabStatus.Ok);
            result.Books.Should().HaveCount(2);
            result.Books[0].Narrator.Should().Be("Ray Porter");
            result.Books[0].Format.Should().Be("m4b");
            result.Books[0].Length.Should().Be("16 hrs");
            result.Books[0].Link.Should().Be("https://mam/tor/download.php/abc");
            result.Books[1].Link.Should().Be("https://mam/tor/download.php/def", "a pre-Usenet torrentLink still counts");
            result.Books[1].Size.Should().BeNull();
            result.Books[1].Seeders.Should().Be(80);
            http.Requests[0].RequestUri!.AbsoluteUri.Should().Be("http://bg:3333/api/search?q=Project%20Hail%20Mary%20Andy%20Weir&category=audiobook&lang=en&sort=seeds");
        }

        [Fact]
        public async Task Search_BookGrabErrorEnvelope_IsRejected_WithTheEnvelope()
        {
            var http = new ScoreHttpFixture();
            http.Responses.Enqueue(new HttpResponseMessage(HttpStatusCode.Unauthorized)
            {
                Content = new StringContent("""{"error":"MAM session expired","code":"MAM_AUTH","hint":"Refresh the token in BookGrab settings"}"""),
            });

            var result = await ClientFor(http).SearchAsync("x", CancellationToken.None);

            result.Status.Should().Be(BookGrabStatus.Rejected);
            result.Books.Should().BeEmpty();
            result.Error!.Code.Should().Be("MAM_AUTH");
            result.Error.Error.Should().Be("MAM session expired");
            result.Error.Hint.Should().Be("Refresh the token in BookGrab settings");
        }

        [Fact]
        public async Task Search_AnythingElse_IsUnreachable()
        {
            var html = new ScoreHttpFixture();
            html.Responses.Enqueue(new HttpResponseMessage(HttpStatusCode.BadGateway) { Content = new StringContent("<html>cloudflare</html>") });
            (await ClientFor(html).SearchAsync("x", CancellationToken.None)).Status.Should().Be(BookGrabStatus.Unreachable);

            var notJson = new ScoreHttpFixture();
            notJson.Enqueue("<html>");
            (await ClientFor(notJson).SearchAsync("x", CancellationToken.None)).Status.Should().Be(BookGrabStatus.Unreachable);

            var noBooks = new ScoreHttpFixture();
            noBooks.Enqueue("""{"hasMore":false}""");
            (await ClientFor(noBooks).SearchAsync("x", CancellationToken.None)).Status.Should().Be(BookGrabStatus.Unreachable);

            var offline = new ScoreHttpFixture { Offline = true };
            var down = await ClientFor(offline).SearchAsync("x", CancellationToken.None);
            down.Status.Should().Be(BookGrabStatus.Unreachable);
            down.Error.Should().BeSameAs(BookGrabError.Unreachable);

            var unconfigured = new ScoreHttpFixture();
            (await ClientFor(unconfigured, string.Empty).SearchAsync("x", CancellationToken.None)).Status.Should().Be(BookGrabStatus.Unreachable);
            ClientFor(unconfigured, string.Empty).IsConfigured.Should().BeFalse();
            unconfigured.Requests.Should().BeEmpty();
        }

        [Fact]
        public async Task Grab_PostsTheTorrentAsAudiobook_AndReadsTheAcknowledgement()
        {
            var http = new ScoreHttpFixture();
            http.Enqueue("""{"success":true,"message":"Added to Transmission","duplicate":false}""");

            var result = await ClientFor(http).GrabAsync(new GrabOrder("https://mam/tor/download.php/abc", "mam", "Project Hail Mary", "Andy Weir", null), CancellationToken.None);

            result.Status.Should().Be(BookGrabStatus.Ok);
            result.Result!.Duplicate.Should().BeFalse();
            result.Result.Message.Should().Be("Added to Transmission");
            http.Requests[0].Method.Should().Be(HttpMethod.Post);
            http.Requests[0].RequestUri!.AbsoluteUri.Should().Be("http://bg:3333/api/grab");
            http.Bodies[0].Should().Be("""{"downloadUrl":"https://mam/tor/download.php/abc","source":"mam","category":"audiobook","title":"Project Hail Mary","author":"Andy Weir","releaseTitle":null}""");
        }

        [Fact]
        public async Task Grab_Duplicate_Rejected_AndUnreachable()
        {
            var dup = new ScoreHttpFixture();
            dup.Enqueue("""{"success":true,"message":"Already in Transmission","duplicate":true}""");
            (await ClientFor(dup).GrabAsync(new GrabOrder("t", "usenet", "T", null, null), CancellationToken.None)).Result!.Duplicate.Should().BeTrue();

            var refused = new ScoreHttpFixture();
            refused.Responses.Enqueue(new HttpResponseMessage(HttpStatusCode.BadGateway)
            {
                Content = new StringContent("""{"error":"Transmission refused","code":"TRANSMISSION_UPSTREAM"}"""),
            });
            var rejected = await ClientFor(refused).GrabAsync(new GrabOrder("t", "usenet", "T", null, null), CancellationToken.None);
            rejected.Status.Should().Be(BookGrabStatus.Rejected);
            rejected.Error!.Code.Should().Be("TRANSMISSION_UPSTREAM");
            rejected.Result.Should().BeNull();

            var notSuccess = new ScoreHttpFixture();
            notSuccess.Enqueue("""{"success":false}""");
            (await ClientFor(notSuccess).GrabAsync(new GrabOrder("t", "usenet", "T", null, null), CancellationToken.None)).Status.Should().Be(BookGrabStatus.Unreachable);

            var offline = new ScoreHttpFixture { Offline = true };
            (await ClientFor(offline).GrabAsync(new GrabOrder("t", "usenet", "T", null, null), CancellationToken.None)).Status.Should().Be(BookGrabStatus.Unreachable);

            (await ClientFor(new ScoreHttpFixture(), "nope").GrabAsync(new GrabOrder("t", "usenet", "T", null, null), CancellationToken.None)).Status.Should().Be(BookGrabStatus.Unreachable);
        }

        [Fact]
        public async Task Status_ReadsTheStatusBody_NullWhenUnusable()
        {
            var http = new ScoreHttpFixture();
            http.Enqueue("""{"ok":true,"version":"1.2.0","mamTokenConfigured":true,"transmissionConfigured":false,"keepalive":{"at":"2026-12-29T10:00:00Z","success":false,"message":"MAM said no","hint":"Log in again"},"copy":{"enabled":true,"pending":0,"copied":3,"failed":0}}""");

            var status = (await ClientFor(http).StatusAsync(CancellationToken.None))!;

            status.MamTokenConfigured.Should().BeTrue();
            status.TransmissionConfigured.Should().BeFalse();
            status.Keepalive!.Success.Should().BeFalse();
            status.Keepalive.Message.Should().Be("MAM said no");
            status.Keepalive.Hint.Should().Be("Log in again");
            http.Requests[0].RequestUri!.AbsoluteUri.Should().Be("http://bg:3333/api/status");

            var down = new ScoreHttpFixture { Offline = true };
            (await ClientFor(down).StatusAsync(CancellationToken.None)).Should().BeNull();

            var html = new ScoreHttpFixture();
            html.Enqueue("<html>");
            (await ClientFor(html).StatusAsync(CancellationToken.None)).Should().BeNull();

            var serverError = new ScoreHttpFixture();
            serverError.Enqueue(HttpStatusCode.InternalServerError);
            (await ClientFor(serverError).StatusAsync(CancellationToken.None)).Should().BeNull();

            (await ClientFor(new ScoreHttpFixture(), string.Empty).StatusAsync(CancellationToken.None)).Should().BeNull();
        }
    }
}
