using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace MarketplaceAnalytics
{
    internal abstract class BaseRequest<T>
    {
        protected abstract void CreateRequest(HttpClient httpClient);
        protected abstract string GetURL();

        public async Task<T> GetRequest(HttpClient httpClient)
        {
            CreateRequest(httpClient);
            HttpResponseMessage response = await httpClient.GetAsync(GetURL());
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
    }
}
