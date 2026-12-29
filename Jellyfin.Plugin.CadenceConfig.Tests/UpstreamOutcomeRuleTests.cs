using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using FluentAssertions;
using Jellyfin.Plugin.CadenceConfig.Metrics;
using Xunit;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    public class UpstreamOutcomeRuleTests
    {
        [Theory]
        [InlineData(HttpStatusCode.OK, UpstreamOutcome.Ok)]
        [InlineData(HttpStatusCode.NoContent, UpstreamOutcome.Ok)]
        [InlineData(HttpStatusCode.Found, UpstreamOutcome.Ok)]
        [InlineData(HttpStatusCode.BadRequest, UpstreamOutcome.ClientError)]
        [InlineData(HttpStatusCode.NotFound, UpstreamOutcome.ClientError)]
        [InlineData(HttpStatusCode.TooManyRequests, UpstreamOutcome.ClientError)]
        [InlineData(HttpStatusCode.InternalServerError, UpstreamOutcome.ServerError)]
        [InlineData(HttpStatusCode.BadGateway, UpstreamOutcome.ServerError)]
        public void FromStatus_GroupsByHundreds(HttpStatusCode status, UpstreamOutcome expected)
        {
            UpstreamOutcomeRule.FromStatus(status).Should().Be(expected);
        }

        [Fact]
        public void FromException_CancellationIsTimeout_EverythingElseIsNetwork()
        {
            UpstreamOutcomeRule.FromException(new TaskCanceledException()).Should().Be(UpstreamOutcome.Timeout);
            UpstreamOutcomeRule.FromException(new OperationCanceledException()).Should().Be(UpstreamOutcome.Timeout);
            UpstreamOutcomeRule.FromException(new HttpRequestException("refused")).Should().Be(UpstreamOutcome.NetworkError);
            UpstreamOutcomeRule.FromException(new InvalidOperationException()).Should().Be(UpstreamOutcome.NetworkError);
        }

        [Fact]
        public void Label_IsSnakeCase()
        {
            UpstreamOutcomeRule.Label(UpstreamOutcome.Ok).Should().Be("ok");
            UpstreamOutcomeRule.Label(UpstreamOutcome.ClientError).Should().Be("client_error");
            UpstreamOutcomeRule.Label(UpstreamOutcome.ServerError).Should().Be("server_error");
            UpstreamOutcomeRule.Label(UpstreamOutcome.Timeout).Should().Be("timeout");
            UpstreamOutcomeRule.Label(UpstreamOutcome.NetworkError).Should().Be("network_error");
        }
    }
}
