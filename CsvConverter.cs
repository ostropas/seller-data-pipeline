using System.Globalization;
using System.Reflection;
using System.Text;

namespace MarketplaceAnalytics;

internal static class CsvConverter
{
    // Exact formats only: a lenient parse could read 01.08 and 08/01 as different days without failing.
    private static readonly string[] DateFormats =
    [
        "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd'T'HH:mm:ss", "yyyy-MM-dd", "dd.MM.yyyy HH:mm:ss", "dd.MM.yyyy",
    ];

    private static readonly Type[] SupportedTypes = [typeof(string), typeof(float), typeof(decimal), typeof(int), typeof(long), typeof(DateTime)];

    public static List<T> Parse<T>(string data, char separator = ';') where T : new()
    {
        PropertyInfo[] properties = typeof(T).GetProperties()
            .Where(property => !Attribute.IsDefined(property, typeof(CsvNoReadAttribute)))
            .ToArray();
        PropertyInfo? unsupported = properties.FirstOrDefault(property => !SupportedTypes.Contains(property.PropertyType));
        if (unsupported != null)
        {
            throw new InvalidOperationException($"{typeof(T).Name}.{unsupported.Name} has a type the CSV converter cannot read");
        }

        List<(int Line, List<string> Fields)> records = ReadRecords(data, separator);
        if (records.Count == 0)
        {
            throw new InvalidDataException("The CSV report is empty");
        }

        if (records[0].Fields.Count != properties.Length)
        {
            throw new InvalidDataException(
                $"The CSV header has {records[0].Fields.Count} columns, {typeof(T).Name} expects {properties.Length}");
        }

        List<T> result = [];
        foreach ((int line, List<string> fields) in records.Skip(1))
        {
            if (fields.Count != properties.Length)
            {
                throw new InvalidDataException($"CSV line {line} has {fields.Count} columns, the header has {properties.Length}");
            }

            T item = new();
            for (int column = 0; column < properties.Length; column++)
            {
                if (fields[column].Length == 0)
                {
                    continue;
                }

                PropertyInfo property = properties[column];
                object value = ReadValue(fields[column], property.PropertyType)
                    ?? throw new InvalidDataException($"CSV line {line}, column {property.Name}: not a valid {property.PropertyType.Name}");
                property.SetValue(item, value);
            }

            result.Add(item);
        }

        return result;
    }

    private static object? ReadValue(string text, Type type)
    {
        CultureInfo invariant = CultureInfo.InvariantCulture;
        if (type == typeof(string))
        {
            return text;
        }

        const NumberStyles decimalNumber = NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite
            | NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;
        if (type == typeof(float))
        {
            return float.TryParse(text, decimalNumber, invariant, out float value) && float.IsFinite(value) ? value : null;
        }

        if (type == typeof(decimal))
        {
            return decimal.TryParse(text, decimalNumber, invariant, out decimal value) ? value : null;
        }

        if (type == typeof(int))
        {
            return int.TryParse(text, NumberStyles.Integer, invariant, out int value) ? value : null;
        }

        if (type == typeof(long))
        {
            return long.TryParse(text, NumberStyles.Integer, invariant, out long value) ? value : null;
        }

        return DateTime.TryParseExact(text, DateFormats, invariant, DateTimeStyles.None, out DateTime date) ? date : null;
    }

    // Quoted values may hold the separator, doubled quotes and line breaks, so the text is read
    // character by character instead of being split on lines and separators.
    private static List<(int Line, List<string> Fields)> ReadRecords(string data, char separator)
    {
        List<(int Line, List<string> Fields)> records = [];
        List<string> fields = [];
        StringBuilder field = new();
        bool inQuotes = false;
        bool afterClosingQuote = false;
        int line = 1;
        int recordLine = 1;
        int quoteLine = 1;

        for (int i = data.StartsWith('\uFEFF') ? 1 : 0; i < data.Length; i++)
        {
            char c = data[i];
            if (inQuotes)
            {
                if (c == '"' && i + 1 < data.Length && data[i + 1] == '"')
                {
                    field.Append('"');
                    i++;
                }
                else if (c == '"')
                {
                    inQuotes = false;
                    afterClosingQuote = true;
                }
                else
                {
                    line += c == '\n' ? 1 : 0;
                    field.Append(c);
                }
            }
            else if (c == separator)
            {
                fields.Add(field.ToString());
                field.Clear();
                afterClosingQuote = false;
            }
            else if (c is '\r' or '\n')
            {
                if (c == '\r' && i + 1 < data.Length && data[i + 1] == '\n')
                {
                    i++;
                }

                EndRecord();
                afterClosingQuote = false;
                line++;
                recordLine = line;
            }
            else if (afterClosingQuote || (c == '"' && field.Length > 0))
            {
                throw new InvalidDataException($"CSV line {line} has a quote inside a value that is not quoted as a whole");
            }
            else if (c == '"')
            {
                inQuotes = true;
                quoteLine = line;
            }
            else
            {
                field.Append(c);
            }
        }

        if (inQuotes)
        {
            throw new InvalidDataException($"The CSV report ends inside a quoted value that starts on line {quoteLine}");
        }

        EndRecord();
        return records;

        void EndRecord()
        {
            fields.Add(field.ToString());
            field.Clear();
            if (fields.Count > 1 || fields[0].Length > 0)
            {
                records.Add((recordLine, fields));
            }

            fields = [];
        }
    }
}

[AttributeUsage(AttributeTargets.Property)]
internal sealed class CsvNoReadAttribute : Attribute
{
}
