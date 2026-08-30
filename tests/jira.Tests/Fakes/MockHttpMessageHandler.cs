using System.Net;

namespace JiraMcpServer.Tests.Fakes;

public sealed class MockHttpMessageHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, HttpResponseMessage> _handler;

    public List<HttpRequestMessage> RecordedRequests { get; } = [];

    public MockHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> handler)
    {
        _handler = handler ?? throw new ArgumentNullException(nameof(handler));
    }

    public MockHttpMessageHandler(HttpStatusCode statusCode, string content, string mediaType = "application/json", IDictionary<string, string>? headers = null)
    {
        _handler = req =>
        {
            var response = new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(content, System.Text.Encoding.UTF8, mediaType)
            };

            if (headers != null)
            {
                foreach (var (k, v) in headers)
                {
                    response.Headers.TryAddWithoutValidation(k, v);
                }
            }

            return response;
        };
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        RecordedRequests.Add(request);
        var response = _handler(request);
        return Task.FromResult(response);
    }
}
