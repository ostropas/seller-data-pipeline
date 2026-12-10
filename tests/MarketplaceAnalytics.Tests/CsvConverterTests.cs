using System.Globalization;
using MarketplaceAnalytics.Ozon.Postings;

namespace MarketplaceAnalytics.Tests;

public sealed class CsvConverterTests : IDisposable
{
    private static readonly string[] Columns =
    [
        "Номер заказа", "Номер отправления", "Принят в обработку", "Дата отгрузки", "Статус", "Дата доставки",
        "Фактическая дата передачи в доставку", "Сумма отправления", "Код валюты отправления", "Наименование товара",
        "OZON id", "Артикул", "Итоговая стоимость товара", "Код валюты товара", "Стоимость товара для покупателя",
        "Код валюты покупателя", "Количество", "Стоимость доставки", "Связанные отправления", "Выкуп товара",
        "Цена товара до скидок", "Скидка %", "Скидка руб", "Акции", "Объемный вес товаров, кг",
    ];

    private readonly CultureInfo _culture = CultureInfo.CurrentCulture;

    public CsvConverterTests() => CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ru-RU");

    public void Dispose() => CultureInfo.CurrentCulture = _culture;

    [Fact]
    public void Reads_decimal_points_on_a_server_with_a_russian_culture()
    {
        Assert.Equal(",", CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator);
        PostingModel posting = Assert.Single(CsvConverter.Parse<PostingModel>(Report(Row(("sum", "12345678.91"), ("weight", "0.35")))));

        Assert.Equal(12345678.91m, posting.sum);
        Assert.Equal(0.35f, posting.weight);
    }

    [Fact]
    public void Keeps_a_row_whose_product_name_contains_the_separator()
    {
        PostingModel posting = Assert.Single(CsvConverter.Parse<PostingModel>(Report(Row(("name", "\"Кружка; 300 мл\"")))));

        Assert.Equal("Кружка; 300 мл", posting.name);
        Assert.Equal(1234567L, posting.ozon_id);
    }

    [Fact]
    public void Keeps_doubled_quotes_inside_a_quoted_value()
    {
        PostingModel posting = Assert.Single(CsvConverter.Parse<PostingModel>(Report(Row(("name", "\"Футболка \"\"Лето\"\"\"")))));

        Assert.Equal("Футболка \"Лето\"", posting.name);
    }

    [Fact]
    public void Reads_rows_with_windows_line_endings_and_a_byte_order_mark()
    {
        string report = "\uFEFF" + Report(Row(("article", "A-1")), Row(("article", "A-2"))).Replace("\n", "\r\n");

        List<PostingModel> postings = CsvConverter.Parse<PostingModel>(report);

        Assert.Equal(["A-1", "A-2"], postings.Select(posting => posting.article));
        Assert.Equal(0.5f, postings[0].weight);
    }

    [Fact]
    public void Reads_dates_in_the_ozon_format()
    {
        PostingModel posting = Assert.Single(CsvConverter.Parse<PostingModel>(Report(Row(("start_processing_date", "2024-08-01 10:15:30")))));

        Assert.Equal(new DateTime(2024, 8, 1, 10, 15, 30), posting.start_processing_date);
    }

    [Fact]
    public void Fails_on_a_value_that_is_not_a_number_and_names_the_line_and_column()
    {
        InvalidDataException e = Assert.Throws<InvalidDataException>(
            () => CsvConverter.Parse<PostingModel>(Report(Row(("sum", "n/a")))));

        Assert.Contains("line 2", e.Message);
        Assert.Contains("sum", e.Message);
        Assert.DoesNotContain("n/a", e.Message);
    }

    [Fact]
    public void Fails_on_a_row_with_a_different_number_of_columns()
    {
        InvalidDataException e = Assert.Throws<InvalidDataException>(
            () => CsvConverter.Parse<PostingModel>(Report(Row(), "1;2;3")));

        Assert.Contains("line 3", e.Message);
    }

    [Fact]
    public void Fails_when_the_header_has_a_different_number_of_columns()
    {
        InvalidDataException e = Assert.Throws<InvalidDataException>(
            () => CsvConverter.Parse<PostingModel>("Номер заказа;Номер отправления\n1;2\n"));

        Assert.Contains("header", e.Message);
    }

    [Fact]
    public void Keeps_a_line_break_inside_a_quoted_value_and_counts_the_lines_after_it()
    {
        InvalidDataException e = Assert.Throws<InvalidDataException>(
            () => CsvConverter.Parse<PostingModel>(Report(Row(("name", "\"Кружка\nбелая\"")), Row(("count", "one")))));

        Assert.Contains("line 4", e.Message);
        Assert.Equal("Кружка\nбелая", Assert.Single(CsvConverter.Parse<PostingModel>(Report(Row(("name", "\"Кружка\nбелая\""))))).name);
    }

    [Fact]
    public void Fails_when_a_quoted_value_is_never_closed()
    {
        InvalidDataException e = Assert.Throws<InvalidDataException>(
            () => CsvConverter.Parse<PostingModel>(Report(Row(("name", "\"Кружка")))));

        Assert.Contains("line 2", e.Message);
    }

    [Theory]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    [InlineData("1e5")]
    [InlineData("1,234.56")]
    public void Rejects_numbers_that_are_not_plain_decimals(string number)
    {
        Assert.Throws<InvalidDataException>(() => CsvConverter.Parse<PostingModel>(Report(Row(("sum", number)))));
        Assert.Throws<InvalidDataException>(() => CsvConverter.Parse<PostingModel>(Report(Row(("weight", number)))));
    }

    [Theory]
    [InlineData("Кружка \"мини\"")]
    [InlineData("\"Кружка\" мини")]
    public void Fails_on_a_quote_inside_a_value_that_is_not_quoted_as_a_whole(string name)
    {
        InvalidDataException e = Assert.Throws<InvalidDataException>(
            () => CsvConverter.Parse<PostingModel>(Report(Row(), Row(("name", name)))));

        Assert.Contains("line 3", e.Message);
    }

    [Fact]
    public void Names_the_line_where_an_unclosed_quote_starts()
    {
        string report = Report(Row(("name", "\"Кружка\nбелая\"")), Row(("weight", "\"0.5")));

        InvalidDataException e = Assert.Throws<InvalidDataException>(() => CsvConverter.Parse<PostingModel>(report));

        Assert.Contains("starts on line 4", e.Message);
    }

    [Fact]
    public void Fails_when_the_report_is_empty()
    {
        Assert.Throws<InvalidDataException>(() => CsvConverter.Parse<PostingModel>(""));
    }

    [Fact]
    public void Leaves_empty_values_at_their_defaults()
    {
        PostingModel posting = Assert.Single(CsvConverter.Parse<PostingModel>(Report(Row(("delivery_date", "")))));

        Assert.Equal(default, posting.delivery_date);
    }

    private static string Report(params string[] rows) =>
        string.Join(";", Columns.Select(column => $"\"{column}\"")) + "\n" + string.Join("\n", rows) + "\n";

    private static string Row(params (string Property, string Value)[] overrides)
    {
        Dictionary<string, string> values = new()
        {
            ["order_id"] = "\"0123456789-0001\"", ["posting_id"] = "\"0123456789-0001-1\"",
            ["start_processing_date"] = "\"2024-08-01 10:15:30\"", ["shipment_date"] = "\"2024-08-02 09:00:00\"",
            ["status"] = "\"Доставлен\"", ["delivery_date"] = "\"2024-08-05 18:00:00\"",
            ["delivery_start_date"] = "\"2024-08-02 12:00:00\"", ["sum"] = "\"1000.00\"", ["send_currency"] = "\"RUB\"",
            ["name"] = "\"Кружка\"", ["ozon_id"] = "\"1234567\"", ["article"] = "\"MUG-1\"", ["final_sum"] = "\"900.00\"",
            ["item_currency"] = "\"RUB\"", ["customer_price"] = "\"950.00\"", ["customer_currency"] = "\"RUB\"",
            ["count"] = "\"1\"", ["delivery_price"] = "\"\"", ["related_deliveries"] = "\"\"", ["repurchase"] = "\"\"",
            ["price_before_sales"] = "\"1200.00\"", ["sale_percent"] = "\"25%\"", ["sale_in_currency"] = "\"300.00\"",
            ["sale_name"] = "\"\"", ["weight"] = "\"0.5\"",
        };
        foreach ((string property, string value) in overrides)
        {
            values[property] = value;
        }

        return string.Join(";", values.Values);
    }
}
