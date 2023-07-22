using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics
{
    internal static class RequestHelper
    {
        private static LogWriter _logWriter;

        public static void Init(LogWriter logWriter)
        {
            _logWriter = logWriter;
        }

        public static async Task TryRunRequest(BaseRequest request, int intervalInSeconds = 300, int countOfTries = 50)
        {
            _logWriter.Log($"Request {request.PublicUrl} started");
            for (int i = 0; i < countOfTries; i++)
            {
                await request.Request();
                if (request.Succeed)
                {
                    _logWriter.Log($"Request {request.PublicUrl} completed");
                    break;
                } else
                {
                    _logWriter.Log($"Request {request.PublicUrl} error, try: {i+1}");
                    await Task.Delay(TimeSpan.FromSeconds(intervalInSeconds));
                }
            }     
        }
    }
}
