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
        protected LogWriter LogWriter;

        protected abstract string Url();
        
        public BaseRequest(HttpClient httpClient, LogWriter logWriter)
        {
            HttpClient = httpClient;
            LogWriter = logWriter;
        }

        public abstract Task Request();
    }

    internal abstract class BaseGetRequest<T> : BaseRequest
    {
        public T Result;
        protected BaseGetRequest(HttpClient httpClient, LogWriter logWriter) : base(httpClient, logWriter)
        {
        }

        protected abstract Task AfterRequest(T response);

        private async Task<T> GetRequest(HttpClient httpClient)
        {
            HttpResponseMessage response = await httpClient.GetAsync(Url());

            if (!response.IsSuccessStatusCode)
            {
                LogWriter.Log($"Request error: {Url()}\n status: {response.StatusCode}\nerror: {response.ReasonPhrase}");
            }

            string data = await response.Content.ReadAsStringAsync();
            try
            {
                T res = JsonConvert.DeserializeObject<T>(data);
                return res;
            }
            catch (Exception e)
            {
                LogWriter.Log($"Can't parse: {Url()}\ndata: {data}\nerror: {e.Message}");
            }
            return default;
        }

        public override async Task Request()
        {
            Result = await GetRequest(HttpClient);
            if (Result == null)
            {
                LogWriter.Log($"Null result: {Url()}");
                return;
            }
            await AfterRequest(Result);
        }
    }

    internal abstract class BasePostRequest<T> : BaseRequest
    {
        public T Result;
        private HttpContent? _content;

        protected BasePostRequest(HttpClient httpClient, HttpContent? httpContent, LogWriter logWriter) : base(httpClient, logWriter)
        {
            _content = httpContent;
        }

        protected abstract Task AfterRequest(T response);

        private async Task<T> Request(HttpClient httpClient, HttpContent? content)
        {
            HttpResponseMessage response = await httpClient.PostAsync(Url(), content);


            if (!response.IsSuccessStatusCode)
            {
                LogWriter.Log($"Request error: {Url()}\n status: {response.StatusCode}\nerror: {response.ReasonPhrase}");
            }


            string data = await response.Content.ReadAsStringAsync();
            try
            {
                T res = JsonConvert.DeserializeObject<T>(data);
                return res;
            }
            catch (Exception e)
            {
                LogWriter.Log($"Can't parse: {Url()}\ndata: {data}\nerror: {e.Message}");
            }
            return default;
        }

        public override async Task Request()
        {
            Result = await Request(HttpClient, _content);
            if (Result == null)
            {
                LogWriter.Log($"Null result: {Url()}");
                return;
            }
            await AfterRequest(Result);
        }
    }
}
