using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.BooksDiscover;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class BookGrabErrorTextTests
    {
        [Fact]
        public void MamAuth_NamesTheSession_WithHintAndBookGrabsWords()
        {
            BookGrabErrorText.Sentence(new BookGrabError { Code = "MAM_AUTH", Error = "MAM session expired", Hint = "Refresh the token in BookGrab" })
                .Should().Be("BookGrab's MyAnonamouse session isn't valid — Refresh the token in BookGrab — MAM session expired");
            BookGrabErrorText.Sentence(new BookGrabError { Code = "mam_auth", Error = string.Empty })
                .Should().Be("BookGrab's MyAnonamouse session isn't valid");
        }

        [Fact]
        public void OtherCodes_NameTheirCause_WithBookGrabsWordsAfterAnEmDash()
        {
            BookGrabErrorText.Sentence(new BookGrabError { Code = "MAM_NOT_CONFIGURED", Error = "No MAM token" })
                .Should().Be("BookGrab has no MyAnonamouse token — No MAM token");
            BookGrabErrorText.Sentence(new BookGrabError { Code = "MAM_UPSTREAM", Error = "MAM returned 502" })
                .Should().Be("MyAnonamouse didn't answer — MAM returned 502");
            BookGrabErrorText.Sentence(new BookGrabError { Code = "TRANSMISSION_UPSTREAM", Error = "Transmission refused" })
                .Should().Be("The download client (Transmission) couldn't take it — Transmission refused");
            BookGrabErrorText.Sentence(new BookGrabError { Code = "BAD_REQUEST", Error = "Search query is required" })
                .Should().Be("BookGrab rejected the request — Search query is required");
        }

        [Fact]
        public void Unreachable_IsOneSentence_WithNoRepeats()
        {
            BookGrabErrorText.Sentence(null).Should().Be("BookGrab isn't reachable right now");
            BookGrabErrorText.Sentence(BookGrabError.Unreachable).Should().Be("BookGrab isn't reachable right now");
            BookGrabErrorText.Sentence(new BookGrabError { Code = "X", Error = "BookGrab isn't reachable right now" })
                .Should().Be("BookGrab isn't reachable right now", "the same words are not repeated");
        }

        [Fact]
        public void Failure_CarriesTheSentence_TheCode_AndTheHint()
        {
            var failure = BookGrabErrorText.Failure(new BookGrabError { Code = "MAM_AUTH", Error = "expired", Hint = "log in" });
            failure.Error.Should().StartWith("BookGrab's MyAnonamouse session isn't valid");
            failure.Code.Should().Be("MAM_AUTH");
            failure.Hint.Should().Be("log in");

            var unreachable = BookGrabErrorText.Failure(null);
            unreachable.Code.Should().Be("UNREACHABLE");
            unreachable.Error.Should().Be("BookGrab isn't reachable right now");
            unreachable.Hint.Should().NotBeNullOrWhiteSpace();

            BookGrabErrorText.Failure(new BookGrabError { Code = " ", Error = "x" }).Code.Should().Be("UNREACHABLE");
            BookGrabErrorText.Failure(new BookGrabError { Code = "MAM_UPSTREAM", Error = "x", Hint = " " }).Hint.Should().BeNull();
        }
    }
}
