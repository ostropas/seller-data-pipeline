using MarketplaceAnalytics.Ozon.Analytics;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System.Collections.Specialized;
using System.Net.Http.Json;
using System.Web;

namespace MarketplaceAnalytics.ApiClients
{
    public interface IApiClient
    {
    }

    public abstract class BaseApiClient : IApiClient
    {
        private const int _requestsIntervalInSeconds = 300;
        private const int _requestTries = 5;

        private HttpClient _httpClient;
        protected ILogger _logger;

        public BaseApiClient(HttpClient httpClient, ILogger logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        private async Task<HttpResponseMessage> SendWithRetries(Func<Task<HttpResponseMessage>> send)
        {
            HttpResponseMessage response;
            int attempt = 0;
            do
            {
                response = await send();
                if (!response.IsSuccessStatusCode)
                {
                    string errorData = await response.Content.ReadAsStringAsync();
                    _logger.LogWarning($"Request error: {errorData}");
                    await Task.Delay(TimeSpan.FromSeconds(_requestsIntervalInSeconds));
                }
            } while (!response.IsSuccessStatusCode && ++attempt < _requestTries);

            return response;
        }

        protected async Task<T?> GetRequest<T>(string url, Action<NameValueCollection>? opt = null)
        {
            UriBuilder uriBuilder = new UriBuilder();
            uriBuilder.Path = url;
            if (opt != null)
            {
                var query = HttpUtility.ParseQueryString(uriBuilder.Query);
                opt(query);
                uriBuilder.Query = query.ToString();
            }

            string pathAndQuery = uriBuilder.Uri.PathAndQuery;

            HttpResponseMessage response = await SendWithRetries(() => _httpClient.GetAsync(pathAndQuery));

            string data = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning($"Request error: {url}" +
                    $"\n status: {response.StatusCode}" +
                    $"\nerror: {response.ReasonPhrase}" +
                    $"\ncode:{response.StatusCode.ToString()}" +
                    $"\ndata:{data}");
                return default;
            }

            try
            {
                return JsonConvert.DeserializeObject<T>(data);
            }
            catch (Exception e)
            {
                _logger.LogError($"Can't parse: {pathAndQuery}\ndata: {data}\nerror: {e.Message}\ncode:{response.StatusCode.ToString()}");
            }
            return default;
        }


        protected async Task<TResponse?> PostRequest<TResponse>(string url, object? request)
        {
            JsonContent? jsonContent = null;
            if (request != null)
            {
                jsonContent = JsonContent.Create(request);
                _logger.LogInformation("Json data {0}", jsonContent.Value);
            }

            HttpResponseMessage response = await SendWithRetries(() => _httpClient.PostAsync(url, jsonContent));

            string data = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning($"Request error: {url}" +
                    $"\n status: {response.StatusCode}" +
                    $"\nerror: {response.ReasonPhrase}" +
                    $"\ncode:{response.StatusCode.ToString()}" +
                    $"\ndata:{data}");
                return default;
            }

            try
            {
                return JsonConvert.DeserializeObject<TResponse>(data);
            }
            catch (Exception e)
            {
                _logger.LogError($"Can't parse: {url}\ndata: {data}\nerror: {e.Message}");
            }

            return default;
        }
    }
}
