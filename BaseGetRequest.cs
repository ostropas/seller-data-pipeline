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
        public bool Succeed { get; protected set; } = true;
        public string PublicUrl => new Uri(HttpClient.BaseAddress, Url()).ToString();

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
                Succeed = false;
            }

            string data = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                LogWriter.Log($"Response data: {data}");
            }

            try
            {
                T res = JsonConvert.DeserializeObject<T>(data);
                return res;
            }
            catch (Exception e)
            {
                LogWriter.Log($"Can't parse: {Url()}\ndata: {data}\nerror: {e.Message}\ncode:{response.StatusCode.ToString()}");
            }
            Succeed = false;
            return default;
        }

        public override async Task Request()
        {
            Succeed = true;
            Result = await GetRequest(HttpClient);
            if (!Succeed) { return; }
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
                LogWriter.Log($"Request error: {Url()}\n status: {response.StatusCode}\nerror: {response.ReasonPhrase}\ncode:{response.StatusCode.ToString()}\n");
                Succeed = false;
            }

            string data = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                LogWriter.Log($"Response data: {data}");
            }

            try
            {
                T res = JsonConvert.DeserializeObject<T>(data);
                return res;
            }
            catch (Exception e)
            {
                LogWriter.Log($"Can't parse: {Url()}\ndata: {data}\nerror: {e.Message}");
            }
            Succeed = false;
            return default;
        }

        public override async Task Request()
        {
            Succeed = true;
            Result = await Request(HttpClient, _content);
            if (!Succeed) { return; }
            await AfterRequest(Result);
        }
    }
}
