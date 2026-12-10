namespace MarketplaceAnalytics.ApiClients;

internal static class OffsetPaging
{
    internal const int MaxPages = 100;

    // A page past the limit fails instead of truncating the data.
    public static async Task<List<T>> ReadAll<T>(
        Func<int, Task<List<T>>> readPage, int pageSize, string endpoint, CancellationToken cancellationToken)
    {
        List<T> all = [];
        for (int page = 0; ; page++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            List<T> rows = await readPage(page * pageSize);
            if (rows.Count == 0)
            {
                return all;
            }

            if (page == MaxPages)
            {
                throw new InvalidOperationException($"{endpoint} has more than {MaxPages} pages of {pageSize} rows");
            }

            all.AddRange(rows);
        }
    }
}
