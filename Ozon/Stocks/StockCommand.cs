using Csv;
using MarketplaceAnalytics.Ozon.Reports;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;

namespace MarketplaceAnalytics.Ozon.Stocks
{
    internal class StockCommand : ICommand
    {
        private HttpClient HttpClient { get; set; }
        private OzonContext OzonContext { get; set; }
        public StockCommand(HttpClient httpClient, OzonContext ozonContext) { 
            HttpClient = httpClient;
            OzonContext = ozonContext;
        }

        public async Task Execute()
        {
            StockRequest stockRequest = new StockRequest(HttpClient, null, OzonContext);
            await stockRequest.Request();

            JsonContent stockReportContent = JsonContent.Create(stockRequest.Result.result);
            ReportInfoRequest reportRequest = new ReportInfoRequest(HttpClient, stockReportContent, OzonContext);
            bool fileCreated = false;
            int attemptToCheckFile = 0;

            while (!fileCreated && attemptToCheckFile++ < 10)
            {
                await reportRequest.Request();

                if (!string.IsNullOrEmpty(reportRequest.Result.result.file))
                {
                    fileCreated = true;
                } else
                {
                    await Task.Delay(1000);
                }
            }

            if (string.IsNullOrEmpty(reportRequest.Result.result.file))
            {
                Console.WriteLine($"Stock command error: report file {stockRequest.Result.result.code} not exist");
                return;
            }

            HttpClient fileClient = new HttpClient();
            Uri uri = new Uri(reportRequest.Result.result.file);
            HttpResponseMessage fileRes = await fileClient.GetAsync(uri);
            fileClient.Dispose();
            string fileStr = await fileRes.Content.ReadAsStringAsync();

            var options = new CsvOptions // Defaults
            {
                Separator = ';', // Autodetects based on first row
                NewLine = Environment.NewLine // The new line string to use when multiline field values are read (Requires "AllowNewLineInEnclosedFieldValues" to be set to "true" for this to have any effect.)
            };

            foreach (var line in Csv.CsvReader.ReadFromText(fileStr, options))
            {
                var m = line;
            }
        }
    }
}
