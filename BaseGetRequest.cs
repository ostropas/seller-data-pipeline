using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace MarketplaceAnalytics
{
    internal abstract class BaseRequest
    {
        protected HttpClient HttpClient;

        protected abstract string Url();
        
        public BaseRequest(HttpClient httpClient)
        {
            HttpClient = httpClient;
        }

        public abstract Task Request();
    }

    internal abstract class BaseGetRequest<T> : BaseRequest
    {
        public T Result;
        protected BaseGetRequest(HttpClient httpClient) : base(httpClient)
        {
        }

        protected abstract Task AfterRequest(T response);

        private async Task<T> GetRequest(HttpClient httpClient)
        {
            HttpResponseMessage response = await httpClient.GetAsync(Url());
            string data = await response.Content.ReadAsStringAsync();
            try
            {
                T res = JsonConvert.DeserializeObject<T>(data);
                return res;
            }
            catch (Exception e)
            {
                Console.WriteLine(e.ToString());
            }
            return default;
        }

        public override async Task Request()
        {
            Result = await GetRequest(HttpClient);
            await AfterRequest(Result);
        }
    }

    internal abstract class BasePostRequest<T> : BaseRequest
    {
        public T Result;
        private HttpContent? _content;

        protected BasePostRequest(HttpClient httpClient, HttpContent? httpContent) : base(httpClient)
        {
            _content = httpContent;
        }

        protected abstract Task AfterRequest(T response);

        private async Task<T> Request(HttpClient httpClient, HttpContent? content)
        {
            HttpResponseMessage response = await httpClient.PostAsync(Url(), content);
            string data = await response.Content.ReadAsStringAsync();
            try
            {
                T res = JsonConvert.DeserializeObject<T>(data);
                return res;
            }
            catch (Exception e)
            {
                Console.WriteLine(e.ToString());
            }
            return default;
        }

        public override async Task Request()
        {
            Result = await Request(HttpClient, _content);
            await AfterRequest(Result);
        }
    }
}
