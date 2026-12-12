using System.Net;
using MarketplaceAnalytics.ApiClients;
using MarketplaceAnalytics.ApiClients.Ozon;
using MarketplaceAnalytics.ApiClients.Wb;
using MarketplaceAnalytics.Ozon.Analytics;
using MarketplaceAnalytics.Ozon.Delivery;
using MarketplaceAnalytics.Ozon.Stocks;
using MarketplaceAnalytics.WB.Campaigns;
using MarketplaceAnalytics.WB.MpStatPrices;

namespace MarketplaceAnalytics.Tests;

public sealed class ApiErrorTests
{
    private static readonly DateTime Now = new(2026, 12, 8, 6, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task A_failed_post_names_the_endpoint_and_status_but_not_the_response_body(HttpStatusCode status)
    {
        StubHttpMessageHandler handler = new("""{"message":"token 0123-secret is invalid"}""", status);

        ApiRequestException error = await Assert.ThrowsAsync<ApiRequestException>(() => Ozon(handler).GetStocks<StockItemModel>(0, TestContext.Current.CancellationToken));

        Assert.Equal($"POST /v2/analytics/stock_on_warehouses failed with status {(int)status}", error.Message);
        Assert.Equal(status, error.StatusCode);
    }

    [Fact]
    public async Task A_failed_get_names_the_path_but_not_the_query_string()
    {
        StubHttpMessageHandler handler = new("", HttpStatusCode.ServiceUnavailable);

        ApiRequestException error = await Assert.ThrowsAsync<ApiRequestException>(() => Wildberries(handler).GetStocks(Now, 1, TestContext.Current.CancellationToken));

        Assert.Equal("GET /api/v1/supplier/stocks failed with status 503", error.Message);
    }

    [Fact]
    public async Task A_body_that_is_not_json_fails_without_quoting_it()
    {
        StubHttpMessageHandler handler = new("<html>secret maintenance page</html>");

        ApiRequestException error = await Assert.ThrowsAsync<ApiRequestException>(() => Wildberries(handler).GetStocks(Now, 1, TestContext.Current.CancellationToken));

        Assert.StartsWith("GET /api/v1/supplier/stocks returned a body that is not a valid List`1 at path", error.Message);
        Assert.DoesNotContain("secret", error.Message);
        Assert.DoesNotContain("<", error.Message);
    }

    [Fact]
    public async Task A_value_of_the_wrong_type_fails_with_its_path_but_not_the_value()
    {
        StubHttpMessageHandler handler = new("""{"result":{"rows":[{"sku":1},{"sku":"secret-sku"}]}}""");

        ApiRequestException error = await Assert.ThrowsAsync<ApiRequestException>(() => Ozon(handler).GetStocks<StockItemModel>(0, TestContext.Current.CancellationToken));

        Assert.Contains("at path 'result.rows[1].sku'", error.Message);
        Assert.DoesNotContain("secret-sku", error.Message);
    }

    [Fact]
    public async Task A_null_body_fails_instead_of_looking_like_no_data()
    {
        StubHttpMessageHandler handler = new("null");

        ApiRequestException error = await Assert.ThrowsAsync<ApiRequestException>(() => Wildberries(handler).GetStocks(Now, 1, TestContext.Current.CancellationToken));

        Assert.Equal("GET /api/v1/supplier/stocks returned an empty body", error.Message);
    }

    [Theory]
    [InlineData("""{}""")]
    [InlineData("""{"result":null}""")]
    [InlineData("""{"result":{}}""")]
    [InlineData("""{"result":{"rows":null}}""")]
    public async Task An_ozon_stock_answer_without_its_rows_fails_instead_of_looking_like_no_stock(string body)
    {
        ApiRequestException error = await Assert.ThrowsAsync<ApiRequestException>(
            () => Ozon(new StubHttpMessageHandler(body)).GetStocks<StockItemModel>(0, TestContext.Current.CancellationToken));

        Assert.StartsWith("POST /v2/analytics/stock_on_warehouses returned a body that is not a valid", error.Message);
    }

    [Theory]
    [InlineData("""{}""")]
    [InlineData("""{"code":7,"message":"internal"}""")]
    public async Task An_ozon_delivery_answer_without_its_result_fails_instead_of_ending_the_paging(string body)
    {
        await Assert.ThrowsAsync<ApiRequestException>(
            () => Ozon(new StubHttpMessageHandler(body)).GetDeliveryItems<DeliveryItemModel>(0, Now, 1, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task An_ozon_analytics_answer_without_its_data_fails()
    {
        await Assert.ThrowsAsync<ApiRequestException>(
            () => Ozon(new StubHttpMessageHandler("""{"result":{}}""")).GetAnalytics(new AnalyticsRequestModel(), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task An_ozon_postings_report_answer_without_a_code_fails()
    {
        await Assert.ThrowsAsync<InvalidDataException>(
            () => Ozon(new StubHttpMessageHandler("""{"result":{"code":""}}""")).CreatePostingReport(DateTime.UtcNow.AddDays(-1), DateTime.UtcNow, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task An_empty_ozon_page_is_still_empty_data()
    {
        Assert.Empty(await Ozon(new StubHttpMessageHandler("""{"result":{"rows":[]}}""")).GetStocks<StockItemModel>(0, TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData(HttpStatusCode.NoContent, "")]
    [InlineData(HttpStatusCode.OK, "")]
    [InlineData(HttpStatusCode.OK, "null")]
    [InlineData(HttpStatusCode.OK, "[]")]
    public async Task The_wildberries_report_past_its_last_row_is_empty_data(HttpStatusCode status, string body)
    {
        Assert.Empty(await Wildberries(new StubHttpMessageHandler(body, status)).GetReports(42, Now, 8, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Other_wildberries_statistics_endpoints_fail_on_no_content()
    {
        ApiRequestException error = await Assert.ThrowsAsync<ApiRequestException>(
            () => Wildberries(new StubHttpMessageHandler("", HttpStatusCode.NoContent)).GetStocks(Now, 1, TestContext.Current.CancellationToken));

        Assert.Equal("GET /api/v1/supplier/stocks returned an empty body", error.Message);
    }

    [Fact]
    public async Task A_seller_without_campaigns_has_no_campaigns()
    {
        Assert.Empty(await Advert(new StubHttpMessageHandler("", HttpStatusCode.NoContent)).GetCampaingins(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Campaigns_that_fail_are_reported_after_the_readable_ones_are_kept()
    {
        RoutingHandler handler = new(request => request.RequestUri!.AbsolutePath switch
        {
            "/adv/v1/adverts" => (HttpStatusCode.OK, """[{"advertId":1},{"advertId":2},{"advertId":3}]"""),
            _ => request.RequestUri.Query switch
            {
                var query when query.Contains("id=1") => (HttpStatusCode.OK, """{"views":10}"""),
                var query when query.Contains("id=2") => (HttpStatusCode.BadRequest, ""),
                _ => (HttpStatusCode.NoContent, ""),
            },
        });

        (List<CampaignInfoModel> infos, AggregateException? failure) =
            await CampaignCommand.ReadCampaigns(Advert(handler), Now, TestContext.Current.CancellationToken);

        Assert.Equal(10, Assert.Single(infos).views);
        Assert.NotNull(failure);
        Assert.StartsWith("Wildberries adv/v1/advert failed for 1 of 3 campaigns: 2", failure.Message);
        Assert.Equal(HttpStatusCode.BadRequest, Assert.IsType<ApiRequestException>(Assert.Single(failure.InnerExceptions)).StatusCode);
    }

    [Fact]
    public async Task Sellers_that_fail_are_reported_after_the_others_prices_are_kept()
    {
        RoutingHandler handler = new(request => request.RequestUri!.Query.Contains("path=Broken")
            ? (HttpStatusCode.InternalServerError, "")
            : (HttpStatusCode.OK, """{"error":false,"data":[{"id":7,"name":"Mug"}]}"""));

        (List<MpStatPricesModel> prices, AggregateException? failure) = await MpStatPricesCommand.ReadPrices(
            MpStats(handler), ["Healthy", "Broken"], Now, TestContext.Current.CancellationToken);

        Assert.Equal(7, Assert.Single(prices).id);
        Assert.NotNull(failure);
        Assert.StartsWith("MPStats prices failed for 1 of 2 sellers: Broken", failure.Message);
    }

    [Fact]
    public async Task Readable_campaigns_and_sellers_leave_no_failure()
    {
        RoutingHandler handler = new(request => request.RequestUri!.AbsolutePath == "/adv/v1/adverts"
            ? (HttpStatusCode.OK, """[{"advertId":1}]""")
            : (HttpStatusCode.OK, """{"views":1}"""));

        (_, AggregateException? failure) = await CampaignCommand.ReadCampaigns(Advert(handler), Now, TestContext.Current.CancellationToken);

        Assert.Null(failure);
    }

    [Fact]
    public async Task A_wildberries_nm_report_error_flag_fails_with_the_page()
    {
        StubHttpMessageHandler handler = new("""{"error":true,"errorText":"period is too long","data":null}""");

        InvalidOperationException error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => Suppliers(handler).GetNmReport(Now, 1, 3, TestContext.Current.CancellationToken));

        Assert.Equal("Wildberries api/v2/nm-report/detail reported an error on page 3: period is too long", error.Message);
    }

    [Fact]
    public async Task A_long_api_error_text_is_cut_to_one_short_line()
    {
        string errorText = "first line\nsecond line " + new string('x', 500);
        StubHttpMessageHandler handler = new($$"""{"error":true,"errorText":{{System.Text.Json.JsonSerializer.Serialize(errorText)}},"data":null}""");

        InvalidOperationException error = await Assert.ThrowsAsync<InvalidOperationException>(() => Suppliers(handler).GetNmReport(Now, 1, 1, TestContext.Current.CancellationToken));

        Assert.DoesNotContain('\n', error.Message);
        Assert.Contains("first line second line xxx", error.Message);
        Assert.EndsWith("…", error.Message);
        Assert.True(error.Message.Length < 300, error.Message);
    }

    [Fact]
    public async Task A_wildberries_nm_report_page_without_cards_fails()
    {
        await Assert.ThrowsAsync<ApiRequestException>(
            () => Suppliers(new StubHttpMessageHandler("""{"error":false,"data":{"page":1,"isNextPage":false}}""")).GetNmReport(Now, 1, 1, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task An_mpstats_answer_without_data_fails()
    {
        await Assert.ThrowsAsync<InvalidDataException>(
            () => MpStats(new StubHttpMessageHandler("""{"error":false}""")).GetPrices("Seller", Now, 1, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task An_mpstats_error_flag_fails_with_the_seller()
    {
        StubHttpMessageHandler handler = new("""{"error":true,"data":[]}""");

        InvalidOperationException error = await Assert.ThrowsAsync<InvalidOperationException>(
            () => MpStats(handler).GetPrices("Seller", Now, 1, TestContext.Current.CancellationToken));

        Assert.Contains("seller Seller", error.Message);
    }

    private static OzonApiClient Ozon(StubHttpMessageHandler handler) =>
        new(handler.CreateClient("https://api-seller.ozon.ru/"));

    private static WbApiClient Wildberries(StubHttpMessageHandler handler) =>
        new(handler.CreateClient("https://statistics-api.wildberries.ru/"));

    private static WbSuppliersApiClient Suppliers(StubHttpMessageHandler handler) =>
        new(handler.CreateClient("https://seller-analytics-api.wildberries.ru/"));

    private static WbAdvertApiClient Advert(HttpMessageHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("https://advert-api.wildberries.ru/") });

    private static WbMPStatApiClient MpStats(HttpMessageHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("https://mpstats.io/") });

    private sealed class RoutingHandler(Func<HttpRequestMessage, (HttpStatusCode Status, string Body)> route) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            (HttpStatusCode status, string body) = route(request);
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
        }
    }
}
