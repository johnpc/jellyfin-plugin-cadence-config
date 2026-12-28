using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using NSubstitute;

namespace Jellyfin.Plugin.CadenceConfig.Tests
{
    /// <summary>A canned HTTP endpoint for the score providers: one response per request, in order, or a scripted failure.</summary>
    internal sealed class ScoreHttpFixture : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = new();

        public List<string> Bodies { get; } = new();

        public Queue<HttpResponseMessage> Responses { get; } = new();

        public bool Offline { get; set; }

        public IHttpClientFactory Factory()
        {
            var factory = Substitute.For<IHttpClientFactory>();
            factory.CreateClient(Arg.Any<string>()).Returns(_ => new HttpClient(this, disposeHandler: false));
            return factory;
        }

        public void Enqueue(string body) => Responses.Enqueue(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) });

        public void Enqueue(HttpStatusCode status, TimeSpan? retryAfter = null)
        {
            var response = new HttpResponseMessage(status);
            if (retryAfter != null)
            {
                response.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(retryAfter.Value);
            }

            Responses.Enqueue(response);
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            Bodies.Add(request.Content == null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken));
            if (Offline)
            {
                throw new HttpRequestException("offline");
            }

            return Responses.Count > 0 ? Responses.Dequeue() : new HttpResponseMessage(HttpStatusCode.NotFound);
        }
    }
}
