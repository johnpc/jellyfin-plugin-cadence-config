using System.Text.Json;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.BooksDiscover;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class BookGrabHealthTests
    {
        private static BookGrabStatusResponse Healthy() => new() { Ok = true, MamTokenConfigured = true, TransmissionConfigured = true, Keepalive = new BookGrabKeepalive { Success = true, Message = "ok" } };

        [Fact]
        public void NoAnswer_IsUnreachable_NoUrl_IsNotConfigured()
        {
            var unreachable = BookGrabHealth.From(null);
            unreachable.State.Should().Be(BookGrabState.Unreachable);
            unreachable.Message.Should().Be("BookGrab isn't reachable right now");
            unreachable.Hint.Should().NotBeNullOrWhiteSpace();

            BookGrabHealth.NotConfigured.State.Should().Be(BookGrabState.NotConfigured);
            BookGrabHealth.NotConfigured.Message.Should().Be("Book requests aren't set up on this server");
            BookGrabHealth.NotConfigured.Hint.Should().BeNull();
        }

        [Fact]
        public void Healthy_IsReady()
        {
            var ready = BookGrabHealth.From(Healthy());
            ready.State.Should().Be(BookGrabState.Ready);
            ready.Hint.Should().BeNull();

            var noKeepaliveYet = Healthy();
            noKeepaliveYet.Keepalive = null;
            BookGrabHealth.From(noKeepaliveYet).State.Should().Be(BookGrabState.Ready, "no keepalive ran yet is not a failure");
        }

        [Fact]
        public void NoMamToken_IsASessionProblem()
        {
            var status = Healthy();
            status.MamTokenConfigured = false;

            var result = BookGrabHealth.From(status);

            result.State.Should().Be(BookGrabState.SessionProblem);
            result.Message.Should().Be("BookGrab has no MyAnonamouse session");
        }

        [Fact]
        public void FailedKeepalive_IsASessionProblem_InBookGrabsWords()
        {
            var status = Healthy();
            status.Keepalive = new BookGrabKeepalive { Success = false, Message = "MAM rejected the session (403)", Hint = "Create a new session at myanonamouse.net" };

            var result = BookGrabHealth.From(status);

            result.State.Should().Be(BookGrabState.SessionProblem);
            result.Message.Should().Be("MAM rejected the session (403)");
            result.Hint.Should().Be("Create a new session at myanonamouse.net");

            status.Keepalive = new BookGrabKeepalive { Success = false, Message = " ", Hint = " " };
            var wordless = BookGrabHealth.From(status);
            wordless.Message.Should().Be("BookGrab's MyAnonamouse session isn't valid");
            wordless.Hint.Should().BeNull();
        }

        [Fact]
        public void NoTransmission_IsATransmissionProblem_SessionProblemsFirst()
        {
            var status = Healthy();
            status.TransmissionConfigured = false;
            BookGrabHealth.From(status).State.Should().Be(BookGrabState.TransmissionProblem);

            status.MamTokenConfigured = false;
            BookGrabHealth.From(status).State.Should().Be(BookGrabState.SessionProblem, "the session is what the admin must fix first");
        }

        [Fact]
        public void State_SerializesByName()
        {
            JsonSerializer.Serialize(BookGrabHealth.NotConfigured).Should().Contain("\"State\":\"NotConfigured\"");
        }
    }
}
