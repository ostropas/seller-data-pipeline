using System.Net;
using System.Text;

namespace MarketplaceAnalytics.Tests;

internal sealed class StubHttpMessageHandler(Func<string, string> respond, HttpStatusCode status = HttpStatusCode.OK) : HttpMessageHandler
{
    public StubHttpMessageHandler(string json, HttpStatusCode status = HttpStatusCode.OK) : this(_ => json, status)
    {
    }

    public List<string> RequestBodies { get; } = [];

    public List<Uri> RequestUris { get; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        string body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);
        RequestBodies.Add(body);
        RequestUris.Add(request.RequestUri!);
        return new HttpResponseMessage(status)
        {
            Content = new StringContent(respond(body), Encoding.UTF8, "application/json"),
        };
    }

    public HttpClient CreateClient(string baseAddress) => new(this) { BaseAddress = new Uri(baseAddress) };
}
