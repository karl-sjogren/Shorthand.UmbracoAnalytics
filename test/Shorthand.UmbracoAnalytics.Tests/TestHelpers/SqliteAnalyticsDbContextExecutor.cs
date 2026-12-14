using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Shorthand.UmbracoAnalytics.Data;

namespace Shorthand.UmbracoAnalytics.Tests.TestHelpers;

/// <summary>
/// Runs analytics database work against a private in-memory SQLite database that lives as long as this instance.
/// </summary>
internal sealed class SqliteAnalyticsDbContextExecutor : IAnalyticsDbContextExecutor, IDisposable {
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<AnalyticsDbContext> _options;

    public SqliteAnalyticsDbContextExecutor() {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        _options = new DbContextOptionsBuilder<AnalyticsDbContext>()
            .UseSqlite(_connection)
            .Options;

        using var context = CreateContext();
        context.Database.EnsureCreated();
    }

    public AnalyticsDbContext CreateContext() =>
        new(_options);

    public async Task<T> ExecuteAsync<T>(Func<AnalyticsDbContext, Task<T>> action, CancellationToken cancellationToken) {
        await using var context = CreateContext();
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        var result = await action(context);
        await transaction.CommitAsync(cancellationToken);

        return result;
    }

    public Task ExecuteAsync(Func<AnalyticsDbContext, Task> action, CancellationToken cancellationToken) =>
        ExecuteAsync<object?>(
            async context => {
                await action(context);
                return null;
            },
            cancellationToken);

    public void Dispose() =>
        _connection.Dispose();
}
