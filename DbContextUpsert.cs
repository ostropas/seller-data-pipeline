using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;

namespace MarketplaceAnalytics;

internal static class DbContextUpsert
{
    public static async Task UpsertAsync<T>(this DbContext context, IEnumerable<T> rows, Expression<Func<T, object>> key,
        CancellationToken cancellationToken)
        where T : class
    {
        List<T> unique = context.LastPerKey(rows, key.Compile());
        if (unique.Count == 0)
        {
            return;
        }

        // FlexLabs splits a long list into several statements; one transaction keeps a failed batch from leaving the others.
        await InTransaction(context, () => context.Set<T>().UpsertRange(unique).On(key).RunAsync(cancellationToken), cancellationToken);
    }

    // A daily snapshot is everything one run returned: rows a later run on the same day no longer returns are deleted too.
    public static Task ReplaceDayAsync<T>(this DbContext context, IEnumerable<T> rows, Func<T, object> key, CancellationToken cancellationToken)
        where T : class, IAdditionalModelInfo, IDailySnapshot
    {
        List<T> unique = context.LastPerKey(rows, key);
        if (unique.Count == 0)
        {
            return Task.CompletedTask;
        }

        string store = unique[0].store_id;
        DateOnly day = unique[0].snapshot_date;
        return context.ReplaceAsync(context.Set<T>().Where(row => row.store_id == store && row.snapshot_date == day), unique, cancellationToken);
    }

    // Rows with child rows have no natural key below the parent: the stored parents are deleted (their children go
    // with them through ON DELETE CASCADE) and the new graphs inserted, in one transaction.
    public static Task ReplaceAsync<T>(this DbContext context, IQueryable<T> stored, IReadOnlyCollection<T> rows, CancellationToken cancellationToken)
        where T : class =>
        InTransaction(context, async () =>
        {
            await stored.ExecuteDeleteAsync(cancellationToken);
            context.Set<T>().AddRange(rows);
            await context.SaveChangesAsync(cancellationToken);
        }, cancellationToken);

    private static async Task InTransaction(DbContext context, Func<Task> work, CancellationToken cancellationToken)
    {
        if (context.Database.CurrentTransaction is not null)
        {
            await work();
            return;
        }

        await using IDbContextTransaction transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await work();
        await transaction.CommitAsync(cancellationToken);
    }

    // ON CONFLICT DO UPDATE cannot change one row twice in a statement, so a key repeated in one response keeps its
    // last row. A key with a null part never conflicts in PostgreSQL, so those rows are all kept.
    public static List<T> LastPerKey<T, TKey>(this DbContext context, IEnumerable<T> rows, Func<T, TKey> key) where T : class
    {
        List<T> all = rows.ToList();
        List<(T Row, int Position, bool NoKey, TKey Key)> entries = all
            .Select((row, position) => (Row: row, Position: position, NoKey: false, Key: key(row)))
            .Select(entry => entry with { NoKey = HasNullPart(entry.Key) })
            .ToList();
        int withoutKey = entries.Count(entry => entry.NoKey);
        if (withoutKey > 0)
        {
            Logger(context).LogWarning("{Table}: {Count} rows have no key and are inserted again on every run",
                context.Model.FindEntityType(typeof(T))?.GetTableName(), withoutKey);
        }

        List<T> kept = entries
            .GroupBy(entry => entry.NoKey ? entry.Position : (object?)entry.Key)
            .Select(group => group.Last())
            .OrderBy(entry => entry.Position)
            .Select(entry => entry.Row)
            .ToList();
        if (kept.Count < all.Count)
        {
            Logger(context).LogWarning(
                "{Table}: {Count} rows repeated a key already in the same response; kept the last of each",
                context.Model.FindEntityType(typeof(T))?.GetTableName(), all.Count - kept.Count);
        }

        return kept;
    }

    private static ILogger Logger(DbContext context) => context.GetService<ILoggerFactory>().CreateLogger(typeof(DbContextUpsert));

    private static bool HasNullPart(object? key) =>
        key is null || key.GetType().GetProperties()
            .Where(property => property.GetIndexParameters().Length == 0)
            .Any(property => property.GetValue(key) is null);
}
