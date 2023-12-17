using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System.Collections.Specialized;
using System.Net.Http.Json;
using System.Web;

namespace MarketplaceAnalytics.ApiClients.Ozon
{
    public interface IApiClient
    {

    }

    public abstract class BaseApiClient : IApiClient
    {
        private const int _requestsIntervalInSeconds = 300;
        private const int _requestTries = 5;

        protected HttpClient HttpClient;
        protected ILogger Logger;

        public BaseApiClient(HttpClient httpClient, ILogger logger)
        {
            HttpClient = httpClient;
            Logger = logger;
        }

        protected async Task<T> GetRequest<T>(string url, Action<NameValueCollection> opt = null)
        {
            Logger.LogInformation($"Request {url} started");
            UriBuilder uriBuilder = new UriBuilder(url);
            if (opt != null)
            {
                var query = HttpUtility.ParseQueryString(uriBuilder.Query);
                opt(query);
                uriBuilder.Query = query.ToString();
            }

            string pathAndQuery = uriBuilder.Uri.PathAndQuery;

            int numberOfTry = 0;
            HttpResponseMessage response = null;

            while (response is not { IsSuccessStatusCode: true } && numberOfTry++ < _requestTries)
            {
                response = await HttpClient.GetAsync(pathAndQuery);
                if (!response.IsSuccessStatusCode)
                {
                    await Task.Delay(TimeSpan.FromSeconds(_requestsIntervalInSeconds));
                }
            }


            string data = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Logger.LogWarning($"Request error: {url}" +
                    $"\n status: {response.StatusCode}" +
                    $"\nerror: {response.ReasonPhrase}" +
                    $"\ncode:{response.StatusCode.ToString()}" +
                    $"\ndata:{data}");
                return default;
            }

            try
            {
                Logger.LogInformation($"Request {url} completed");
                T res = JsonConvert.DeserializeObject<T>(data);
                return res;
            }
            catch (Exception e)
            {
                Logger.LogError($"Can't parse: {pathAndQuery}\ndata: {data}\nerror: {e.Message}\ncode:{response.StatusCode.ToString()}");
            }
            return default;
        }


        protected async Task<TResponse> PostRequest<TResponse, TRequest>(string url, TRequest request = null) where TRequest : class
        {
            Logger.LogInformation($"Request {url} started");
            JsonContent jsonContent = null;
            if (request != null)
            {
                jsonContent = JsonContent.Create(request);
            }
            int numberOfTry = 0;
            HttpResponseMessage response = null;

            while (response is not { IsSuccessStatusCode: true } && numberOfTry++ < _requestTries)
            {
                response = await HttpClient.PostAsync(url, jsonContent);
                if (!response.IsSuccessStatusCode)
                {
                    await Task.Delay(TimeSpan.FromSeconds(_requestsIntervalInSeconds));
                }
            }

            string data = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Logger.LogWarning($"Request error: {url}" +
                    $"\n status: {response.StatusCode}" +
                    $"\nerror: {response.ReasonPhrase}" +
                    $"\ncode:{response.StatusCode.ToString()}" +
                    $"\ndata:{data}");
                return default;
            }

            try
            {
                Logger.LogInformation($"Request {url} completed");
                TResponse res = JsonConvert.DeserializeObject<TResponse>(data);
                return res;
            }
            catch (Exception e)
            {
                Logger.LogError($"Can't parse: {url}\ndata: {data}\nerror: {e.Message}");
            }

            return default;
        }
    }
}
