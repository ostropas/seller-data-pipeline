using Newtonsoft.Json;
using System.Collections.Specialized;
using System.Net;
using System.Net.Http.Json;
using System.Web;

namespace MarketplaceAnalytics.ApiClients
{
    public interface IApiClient
    {
    }

    public abstract class BaseApiClient : IApiClient
    {
        private readonly HttpClient _httpClient;

        protected BaseApiClient(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        protected async Task<T> GetRequest<T>(string url, Action<NameValueCollection>? opt, CancellationToken cancellationToken) =>
            (await SendGet<T>(url, opt, allowNoContent: false, cancellationToken))!;

        // For endpoints that answer "no data" with 204, an empty body or null; returns null for those answers only.
        protected Task<T?> GetRequestOrNoContent<T>(string url, Action<NameValueCollection>? opt, CancellationToken cancellationToken) where T : class =>
            SendGet<T>(url, opt, allowNoContent: true, cancellationToken);

        private async Task<T?> SendGet<T>(string url, Action<NameValueCollection>? opt, bool allowNoContent, CancellationToken cancellationToken)
        {
            UriBuilder uriBuilder = new UriBuilder();
            uriBuilder.Path = url;
            if (opt != null)
            {
                var query = HttpUtility.ParseQueryString(uriBuilder.Query);
                opt(query);
                uriBuilder.Query = query.ToString();
            }

            using HttpResponseMessage response = await _httpClient.GetAsync(uriBuilder.Uri.PathAndQuery, cancellationToken);
            return await ReadResponse<T>(response, $"GET {uriBuilder.Uri.AbsolutePath}", allowNoContent, cancellationToken);
        }

        protected async Task<TResponse> PostRequest<TResponse>(string url, object? request, CancellationToken cancellationToken)
        {
            using JsonContent? content = request != null ? JsonContent.Create(request) : null;
            using HttpResponseMessage response = await _httpClient.PostAsync(url, content, cancellationToken);
            return (await ReadResponse<TResponse>(response, $"POST /{url.TrimStart('/')}", allowNoContent: false, cancellationToken))!;
        }

        // The endpoint is the method and path only: the query string and the body may carry seller data.
        // Returns null only when allowNoContent is set; every other empty answer throws.
        private static async Task<T?> ReadResponse<T>(HttpResponseMessage response, string endpoint, bool allowNoContent, CancellationToken cancellationToken)
        {
            if (!response.IsSuccessStatusCode)
            {
                throw new ApiRequestException($"{endpoint} failed with status {(int)response.StatusCode}", response.StatusCode);
            }

            string data = await response.Content.ReadAsStringAsync(cancellationToken);
            bool noContent = response.StatusCode == HttpStatusCode.NoContent || string.IsNullOrWhiteSpace(data) || data.Trim() == "null";
            if (noContent)
            {
                return allowNoContent ? default : throw new ApiRequestException($"{endpoint} returned an empty body", response.StatusCode);
            }

            T? result;
            try
            {
                result = JsonConvert.DeserializeObject<T>(data);
            }
            catch (JsonException e)
            {
                // Newtonsoft quotes the offending value in its messages, so only its position is kept.
                throw new ApiRequestException($"{endpoint} returned a body that is not a valid {typeof(T).Name} {JsonPosition(e)}", response.StatusCode);
            }

            return result ?? throw new ApiRequestException($"{endpoint} returned an empty body", response.StatusCode);
        }

        private const int MaxErrorTextLength = 200;

        // The error text an API puts next to its error flag is the only clue to the cause, so it is kept, but cut short
        // and on one line, so a long or crafted text cannot flood or split the log.
        protected static string ErrorText(string? text)
        {
            string oneLine = string.Join(' ', (text ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
            return oneLine.Length <= MaxErrorTextLength ? oneLine : oneLine[..MaxErrorTextLength] + "…";
        }

        private static string JsonPosition(JsonException e) => e switch
        {
            JsonReaderException reader => $"at path '{reader.Path}', line {reader.LineNumber}, position {reader.LinePosition}",
            JsonSerializationException serialization => $"at path '{serialization.Path}', line {serialization.LineNumber}, position {serialization.LinePosition}",
            _ => "",
        };
    }
}
