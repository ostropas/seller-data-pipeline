using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace MarketplaceAnalytics
{
    public abstract class BaseRequest : IDisposable
    {
        public bool Succeed { get; protected set; } = true;
        public string PublicUrl => new Uri(HttpClient.BaseAddress, Url()).ToString();

        protected HttpClient HttpClient;
        protected LogWriter LogWriter;

        protected abstract string Url();
        
        public BaseRequest(Func<HttpClient> httpClientCreator, LogWriter logWriter)
        {
            HttpClient = httpClientCreator.Invoke();
            LogWriter = logWriter;
        }

        public abstract Task Request();

        public void Dispose()
        {
            HttpClient.Dispose();
        }
    }

    internal abstract class BaseGetRequest<T> : BaseRequest
    {
        public T Result;
        protected BaseGetRequest(Func<HttpClient> httpClientCreator, LogWriter logWriter) : base(httpClientCreator, logWriter)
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

        protected BasePostRequest(Func<HttpClient> httpClientCreator, HttpContent? httpContent, LogWriter logWriter) : base(httpClientCreator, logWriter)
        {
            _content = httpContent;
        }

        public void UpdateHttpContent(HttpContent content) => _content = content;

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
