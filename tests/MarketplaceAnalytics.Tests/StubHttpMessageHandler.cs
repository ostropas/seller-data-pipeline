using System.Net;
using System.Text;

namespace MarketplaceAnalytics.Tests;

internal sealed class StubHttpMessageHandler(Func<string, string> respond, HttpStatusCode status = HttpStatusCode.OK) : HttpMessageHandler
{
    public StubHttpMessageHandler(string json, HttpStatusCode status = HttpStatusCode.OK) : this(_ => json, status)
    {
    }

    public List<string> RequestBodies { get; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        string body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);
        RequestBodies.Add(body);
        return new HttpResponseMessage(status)
        {
            Content = new StringContent(respond(body), Encoding.UTF8, "application/json"),
        };
    }

    public HttpClient CreateClient(string baseAddress) => new(this) { BaseAddress = new Uri(baseAddress) };
}
