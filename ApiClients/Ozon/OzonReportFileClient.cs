namespace MarketplaceAnalytics.ApiClients.Ozon;

// Report files are served from a separate host by a signed link; this client carries no Ozon credentials.
internal sealed class OzonReportFileClient(HttpClient httpClient)
{
    public async Task<string> Download(Uri file, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await httpClient.GetAsync(file, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            // The query string of a signed link is a credential, so only the host is named.
            throw new HttpRequestException(
                $"Downloading the Ozon report file from {file.Host} failed with status {(int)response.StatusCode}",
                null, response.StatusCode);
        }

        return await response.Content.ReadAsStringAsync(cancellationToken);
    }
}
