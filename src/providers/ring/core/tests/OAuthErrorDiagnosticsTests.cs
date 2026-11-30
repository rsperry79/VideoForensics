using System.Collections.Generic;
using System.Collections.Specialized;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

using VideoForensics.Providers.Ring.Exceptions;

namespace VideoForensics.Providers.Ring.Core.Tests
{
    /// <summary>
    /// Covers the diagnostic event written when Ring's OAuth endpoint rejects a request. Only status and
    /// response headers are logged, never the body, because a successful body carries tokens.
    /// </summary>
    public class OAuthErrorDiagnosticsTests
    {
        private sealed class FixedResponseHandler : HttpMessageHandler
        {
            private readonly HttpResponseMessage _response;

            public FixedResponseHandler(HttpResponseMessage response)
            {
                _response = response;
            }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                return Task.FromResult(_response);
            }
        }

        [Fact]
        public async Task OAuthPost_406_LogsStatusAndResponseHeaders()
        {
            var response = new HttpResponseMessage(HttpStatusCode.NotAcceptable)
            {
                Content = new StringContent("406 Not Acceptable")
            };
            response.Headers.TryAddWithoutValidation("Server", "cloudflare");
            response.Headers.TryAddWithoutValidation("CF-RAY", "abc123-IAD");

            var messages = new List<string>();
            void Capture(ApiLifecycleEvent e) => messages.Add(e.Message);
            ApiRawLogger.OnEvent += Capture;
            try
            {
                var http = new HttpUtility(messageHandler: new FixedResponseHandler(response));

                AuthenticationFailedException ex = await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
                    http.OAuthPost(new Uri("https://oauth.ring.com/oauth/token"), new Dictionary<string, string>(), new NameValueCollection()));
                Assert.Contains("server=cloudflare", ex.Message, StringComparison.Ordinal);
                Assert.Contains("cf-ray=abc123-IAD", ex.Message, StringComparison.Ordinal);
            }
            finally
            {
                ApiRawLogger.OnEvent -= Capture;
            }

            string diagnostic = Assert.Single(messages, m => m.Contains("HTTP 406", StringComparison.Ordinal));
            Assert.Contains("server=cloudflare", diagnostic, StringComparison.Ordinal);
            Assert.Contains("cf-ray=abc123-IAD", diagnostic, StringComparison.Ordinal);
            Assert.DoesNotContain("access_token", diagnostic, StringComparison.OrdinalIgnoreCase);
        }
    }
}
